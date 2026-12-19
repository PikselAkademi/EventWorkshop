using System.Net.Http.Json;
using System.Text.Json;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EventWorkshop.Tests;

/// <summary>Workshop'un HTTP senaryolarını uygulamanın test sunucusu üzerinden doğrular.</summary>
public class ApiTests
{
    /// <summary>Swagger, giriş, rol kontrolü, etkinlik ve katılımcı kaydı adımlarını sırayla çalıştırır.</summary>
    [Fact]
    public async Task WorkshopFlow()
    {
        // SQLite bellek veritabanı, bağlantı açık kaldığı sürece bu testin istekleri arasında paylaşılır.
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        // Test sunucusu Swagger için Development ortamını ve yalnızca bu çalıştırmada kullanılan JWT anahtarını kullanır.
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development")
                .UseSetting("Demo:Initialize", "false")
                .UseSetting("Jwt:Key", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));

            // Uygulamanın SQL Server sağlayıcısını test süresince SQLite ile değiştir.
            builder.ConfigureServices(s =>
            {
                s.RemoveAll<IDbContextOptionsConfiguration<WorkshopDb>>();
                s.RemoveAll<DbContextOptions<WorkshopDb>>();
                s.AddDbContext<WorkshopDb>(o => o.UseSqlite(connection));
            });
        });

        const string password = "Test-only-12345";
        // Demo başlangıcı kapalı olduğu için örnek hesapları test veritabanına burada yükle.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkshopDb>();
            await db.Database.EnsureCreatedAsync();
            await Seeder.SeedAsync(db, new PasswordHasher<Account>(), password);
        }

        // Test istemcisi HTTPS adresiyle başladığında API'nin HTTPS yönlendirmesine takılmaz.
        HttpClient Client() => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        // Ayrı istemciler, her rolün Bearer tokenını kendi Authorization başlığında saklar.
        using var anon = Client();
        using var admin = Client();
        using var user = Client();
        using var other = Client();

        // Beklenen durum kodunu JSON'u okumadan önce kontrol et. Test hata verirse yanıt gövdesini de göster.
        static async Task<JsonElement> Json(HttpResponseMessage result, int status = 200)
        {
            var body = await result.Content.ReadAsStringAsync();
            Assert.True((int)result.StatusCode == status, $"{result.StatusCode} {body}");
            return JsonSerializer.Deserialize<JsonElement>(body);
        }

        // Uygulamadan alınan gerçek JWT, aynı istemcinin sonraki çağrılarında gönderilir.
        async Task Login(HttpClient client, string name)
        {
            var result = await Json(await client.PostAsJsonAsync(
                "/api/auth/login", new { email = name + "@example.com", password }));
            client.DefaultRequestHeaders.Authorization = new("Bearer", result.GetProperty("accessToken").GetString());
        }

        // Geliştirme ortamında Aspire sağlık uçları ve veritabanı hazır olma kontrolü birlikte çalışır.
        Assert.Equal(200, (int)(await anon.GetAsync("/health")).StatusCode);
        Assert.Equal(200, (int)(await anon.GetAsync("/alive")).StatusCode);
        Assert.Equal(200, (int)(await anon.GetAsync("/ready")).StatusCode);

        // Swagger UI'ın açılır listesi her iki belgeyi kendi adı ve adresiyle sunar.
        var swaggerPage = await anon.GetStringAsync("/swagger/index.html");
        Assert.Contains("index.js", swaggerPage);
        var swaggerConfig = await anon.GetStringAsync("/swagger/index.js");
        Assert.Contains("Swagger (Swashbuckle) v1", swaggerConfig);
        Assert.Contains("v1/swagger.json", swaggerConfig);
        Assert.Contains("OpenAPI (ASP.NET Core) v1", swaggerConfig);
        Assert.Contains("../openapi/v1.json", swaggerConfig);

        // Bearer gereksinimi iki belgede de yalnızca korumalı işleme eklenir.
        foreach (var documentPath in new[] { "/swagger/v1/swagger.json", "/openapi/v1.json" })
        {
            var spec = await Json(await anon.GetAsync(documentPath));
            var eventsPath = spec.GetProperty("paths").GetProperty("/api/events");
            var createEvent = eventsPath.GetProperty("post");

            Assert.Equal("Etkinlik oluşturur.", createEvent.GetProperty("summary").GetString());
            Assert.True(createEvent.GetProperty("security")[0].TryGetProperty("Bearer", out _));
            Assert.False(eventsPath.GetProperty("get").TryGetProperty("security", out _));
            Assert.True(createEvent.GetProperty("responses").TryGetProperty("429", out _));
            Assert.True(eventsPath.GetProperty("get").GetProperty("responses").TryGetProperty("429", out _));
            Assert.Equal("bearer", spec.GetProperty("components").GetProperty("securitySchemes")
                .GetProperty("Bearer").GetProperty("scheme").GetString());
        }

        // Profil isteği token gerektirir. Seed'deki pasif hesap da doğru parolayla token alamaz.
        Assert.Equal(401, (int)(await anon.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(401, (int)(await anon.PostAsJsonAsync(
            "/api/auth/login", new { email = "mehmet@example.com", password })).StatusCode);

        await Login(admin, "admin");
        await Login(user, "ahmet");
        await Login(other, "ayse");

        // Kullanıcı kimliğini profil yanıtından al. Yönetici ayrıntı sorgusu ve durum değişikliği bu kimliği kullanır.
        var profile = await Json(await user.GetAsync("/api/auth/me"));
        var uid = profile.GetProperty("id").GetInt32();
        await Json(await admin.GetAsync("/api/accounts"));
        await Json(await admin.GetAsync($"/api/accounts/{uid}"));

        await Json(await anon.GetAsync("/api/events?page=1&pageSize=10"));

        // Anonim kayıt isteği Admin rolü göndermeye çalışsa da açılan hesap User rolünde kalır.
        var created = await Json(await anon.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Test User",
            email = "test@example.com",
            password,
            role = "Admin"
        }), 201);
        Assert.Equal("User", created.GetProperty("role").GetString());

        // Admin yeni bir kategori açabilir. Aynı işlem anonim istek ve User rolü için kapalıdır.
        const string categories = "/api/categories";
        var categoryData = new { name = "  Mobil Geliştirme  " };
        Assert.Equal(401, (int)(await anon.PostAsJsonAsync(categories, categoryData)).StatusCode);
        Assert.Equal(403, (int)(await user.PostAsJsonAsync(categories, categoryData)).StatusCode);
        Assert.Equal(400, (int)(await admin.PostAsJsonAsync(categories, new { name = " " })).StatusCode);

        using var categoryResponse = await admin.PostAsJsonAsync(categories, categoryData);
        var category = await Json(categoryResponse, 201);
        var categoryId = category.GetProperty("id").GetInt32();
        var categoryPath = $"{categories}/{categoryId}";
        Assert.Equal("Mobil Geliştirme", category.GetProperty("name").GetString());
        Assert.Equal(categoryPath, categoryResponse.Headers.Location?.AbsolutePath);
        Assert.Equal(categoryId, (await Json(await anon.GetAsync(categoryPath))).GetProperty("id").GetInt32());
        var categoryList = await Json(await anon.GetAsync(categories));
        Assert.Contains(categoryList.EnumerateArray(), row => row.GetProperty("id").GetInt32() == categoryId);

        // Yeni kategoriyle kayıt kabul edebilecek, geleceğe tarihli bir etkinlik oluştur.
        var data = new
        {
            title = "Workshop",
            categoryId,
            location = "Antalya",
            startDate = DateTimeOffset.UtcNow.AddDays(1),
            endDate = DateTimeOffset.UtcNow.AddDays(2),
            capacity = 1
        };

        const string events = "/api/events";
        // 403 rol kuralını, 400 ise yöneticinin isteğinde kapasite doğrulamasını sınar.
        Assert.Equal(403, (int)(await user.PostAsJsonAsync(events, data)).StatusCode);
        Assert.Equal(400, (int)(await admin.PostAsJsonAsync(events, data with { capacity = 0 })).StatusCode);
        var item = await Json(await admin.PostAsJsonAsync(events, data), 201);
        var path = events + "/" + item.GetProperty("id").GetInt32();
        Assert.Equal(204, (int)(await admin.PutAsJsonAsync(path, data)).StatusCode);

        // Kategori yeniden adlandırıldığında etkinlik aynı kimliğe bağlı kalır ve yeni adını gösterir.
        var renamedCategory = new { name = "Mobil API Geliştirme" };
        Assert.Equal(403, (int)(await user.PutAsJsonAsync(categoryPath, renamedCategory)).StatusCode);
        Assert.Equal(400, (int)(await admin.PutAsJsonAsync(categoryPath, new { name = new string('a', 81) })).StatusCode);
        Assert.Equal(204, (int)(await admin.PutAsJsonAsync(categoryPath, renamedCategory)).StatusCode);
        var eventDetails = await Json(await anon.GetAsync(path));
        Assert.Equal(categoryId, eventDetails.GetProperty("categoryId").GetInt32());
        Assert.Equal(renamedCategory.name, eventDetails.GetProperty("category").GetString());

        // İlk kayıt tek kişilik kontenjanı doldurur. Aynı kullanıcı için mükerrer kayıt,
        // diğer kullanıcı için dolu kontenjan 409 ile sonuçlanmalıdır.
        var book = path + "/registrations";
        var ticket = await Json(await user.PostAsync(book, null), 201);
        Assert.Equal(1, (await Json(await user.GetAsync("/api/registrations/me"))).GetArrayLength());
        Assert.Equal(409, (int)(await user.PostAsync(book, null)).StatusCode);
        Assert.Equal(409, (int)(await other.PostAsync(book, null)).StatusCode);

        // Kullanılan kategoriyi silme isteği reddedilir. Etkinlik ve katılımcı kaydı erişilebilir kalır.
        Assert.Equal(403, (int)(await user.DeleteAsync(categoryPath)).StatusCode);
        Assert.Equal(409, (int)(await admin.DeleteAsync(categoryPath)).StatusCode);
        await Json(await anon.GetAsync(path));

        // Kullanıcı kendi kayıtlarını görebilir. Tüm katılımcıların listesi yöneticiye açıktır.
        Assert.Equal(403, (int)(await user.GetAsync(book)).StatusCode);
        Assert.Equal(1, (await Json(await admin.GetAsync(book))).GetArrayLength());

        // Başkasının kaydını silme isteği 404 döner. Kaydın sahibi aynı kimlikle silme yapabilir.
        var cancel = "/api/registrations/" + ticket.GetProperty("id").GetInt32();
        Assert.Equal(404, (int)(await other.DeleteAsync(cancel)).StatusCode);
        Assert.Equal(204, (int)(await user.DeleteAsync(cancel)).StatusCode);

        // Silme sonrası herkese açık detay isteği 404 dönerek etkinliğin kaldırıldığını doğrular.
        Assert.Equal(204, (int)(await admin.DeleteAsync(path)).StatusCode);
        Assert.Equal(404, (int)(await anon.GetAsync(path)).StatusCode);
        Assert.Equal(204, (int)(await admin.DeleteAsync(categoryPath)).StatusCode);
        Assert.Equal(404, (int)(await anon.GetAsync(categoryPath)).StatusCode);
        Assert.Equal(404, (int)(await admin.DeleteAsync(categoryPath)).StatusCode);

        // Token ilk girişte alınmış olsa da hesap kapatılınca sonraki istekte reddedilmelidir.
        Assert.Equal(204, (int)(await admin.PatchAsJsonAsync(
            $"/api/accounts/{uid}/status", new { isActive = false })).StatusCode);
        Assert.Equal(401, (int)(await user.GetAsync("/api/auth/me")).StatusCode);

        // Aynı IP'yi paylaşan oturumlarda bir hesabın kayıt kotası diğer hesabı engellemez.
        for (var request = 0; request < 20; request++)
        {
            using var missing = await admin.DeleteAsync(cancel);
            Assert.Equal(404, (int)missing.StatusCode);
        }

        using var blockedAdmin = await admin.DeleteAsync(cancel);
        using var allowedOther = await other.DeleteAsync(cancel);
        Assert.Equal(429, (int)blockedAdmin.StatusCode);
        Assert.Equal(404, (int)allowedOther.StatusCode);
    }
}
