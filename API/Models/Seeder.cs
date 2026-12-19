using EventWorkshop.API.Constants;
using EventWorkshop.API.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Models;

/// <summary>Workshop için demo şemasını ve eğitim senaryolarında kullanılan örnek verileri hazırlar.</summary>
public static class Seeder
{
    /// <summary>Uygulama başlangıcında bekleyen migration'ları uygular ve gerekirse demo verilerini ekler.</summary>
    /// <param name="services">DbContext ve parola hasher servislerinin bulunduğu uygulama servis sağlayıcısı.</param>
    /// <param name="password">Örnek hesaplar için yapılandırmadan alınan ortak demo parolası.</param>
    public static async Task InitializeAsync(IServiceProvider services, string? password)
    {
        // Uygulama başlarken henüz HTTP isteği yoktur. DbContext için burada bir kapsam açılır.
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkshopDb>();
        // Örnek satırları eklemeden önce bekleyen migration'ları uygula.
        await db.Database.MigrateAsync();

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Account>>();
        await SeedAsync(db, hasher, password ?? throw new InvalidOperationException("Demo parolası eksik."));
    }

    /// <summary>Hesap tablosu boşsa kullanıcıları, kategorileri, etkinlikleri ve bir örnek katılımcı kaydını ekler.</summary>
    /// <param name="db">Demo verilerinin ekleneceği hazır veritabanı bağlamı.</param>
    /// <param name="hasher">Demo parolasından saklanabilir parola özeti üreten servis.</param>
    /// <param name="password">Demo hesaplarıyla oturum açmak için kullanılacak parola.</param>
    public static async Task SeedAsync(WorkshopDb db, IPasswordHasher<Account> hasher, string password)
    {
        // Mevcut hesaplar varsa demo verisini yeniden ekleme ve parolaları değiştirme.
        if (await db.Accounts.AnyAsync())
            return;

        // Her örnek hesap için ortak demo parolasından ayrı bir parola özeti üret.
        Account CreateAccount(string name, string emailPrefix, string role = Roles.User, bool active = true)
        {
            var account = new Account
            {
                FullName = name,
                Email = emailPrefix + "@example.com",
                Role = role,
                IsActive = active
            };
            account.PasswordHash = hasher.HashPassword(account, password);
            return account;
        }

        // Workshop'ta yetkili işlem, normal kullanıcı ve başarısız giriş bu hesaplarla denenir.
        var admin = CreateAccount("Sistem Yöneticisi", "admin", Roles.Admin);
        var ahmet = CreateAccount("Ahmet Yılmaz", "ahmet");
        var ayse = CreateAccount("Ayşe Demir", "ayse");
        var mehmet = CreateAccount("Mehmet Kaya", "mehmet", active: false);
        db.Accounts.AddRange(admin, ahmet, ayse, mehmet);

        var categoryNames = new[] { "Yazılım", "Veri", "Bulut", "Tasarım", "Yapay zekâ" };
        var categories = categoryNames.Select(name => new Category { Name = name }).ToArray();
        db.Categories.AddRange(categories);

        var eventTitles = new[] { "Antalya API Workshop", "SQL Server Atölyesi", "Azure Buluşması", "UX Laboratuvarı", "Model Değerlendirme" };
        for (int i = 0; i < 20; i++)
        {
            // Geçmiş tarihli ve pasif etkinlikler kayıt kurallarını göstermek için örneğe dahil edilir.
            var start = DateTimeOffset.UtcNow.AddDays(i == 3 ? -5 : i + 7);
            var workshopEvent = new Event
            {
                Title = $"{eventTitles[i % eventTitles.Length]} • {i / eventTitles.Length + 1}",
                Category = categories[i % categories.Length],
                CreatedBy = admin,
                StartDate = start,
                EndDate = start.AddHours(4),
                Location = "Antalya",
                IsActive = i != 2,
                Capacity = i == 1 ? 1 : 30
            };

            // Kapasitesi bir olan etkinliği doldur. Böylece dolu kontenjan senaryosu hazır olur.
            if (i == 1)
                workshopEvent.Registrations.Add(new Registration { Account = ayse });

            db.Events.Add(workshopEvent);
        }

        await db.SaveChangesAsync();
    }
}
