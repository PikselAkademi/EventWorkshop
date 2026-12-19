using EventWorkshop.API.Extensions;
using EventWorkshop.API.Middleware;
using EventWorkshop.API.Models;
using EventWorkshop.API.Services;
using EventWorkshop.ServiceDefaults.Extensions;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Aspire şablonu ortak ayarları kurar. Workshop uzantısı özel metrikleri ve SQL izlerini ekler.
builder.AddServiceDefaults();
builder.AddWorkshopTelemetry();

// AppHost, DefaultConnection değerini API'nin yapılandırmasına aktarır.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<WorkshopDb>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddWorkshopAuth(builder.Configuration);
// Kayıt servisi ve DbContext aynı HTTP isteğinin kapsamını paylaşır.
builder.Services.AddScoped<RegistrationService>();

builder.Services.AddControllers();
// Merkezi hata işleyicisi, işlenmeyen hatalar için standart ProblemDetails yanıtı üretebilir.
builder.Services.AddProblemDetails();
builder.Services.AddWorkshopRateLimiting();
builder.Services.AddWorkshopSwagger();
builder.Services.AddWorkshopOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Yerel şema ve örnek veriler, yalnızca demo başlatma ayarı açıksa hazırlanır.
    if (app.Configuration.GetValue<bool>("Demo:Initialize"))
        await Seeder.InitializeAsync(app.Services, app.Configuration["Demo:Password"]);

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        // Açılır listeden aynı API'nin iki belge üreticisi arasında geçiş yapılabilir.
        options.SwaggerEndpoint("v1/swagger.json", "Swagger (Swashbuckle) v1");
        options.SwaggerEndpoint("../openapi/v1.json", "OpenAPI (ASP.NET Core) v1");
    });
    app.MapOpenApi();
    app.MapDevelopmentEndpoints();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseMiddleware<RequestTelemetryMiddleware>(app.Logger);
app.UseExceptionHandler();
// Önce token istek sahibini tanımlar, sonra endpoint'in erişim kuralları uygulanır.
app.UseAuthentication();
// Doğrulanmış istekler hesap kimliğine göre, anonim istekler IP adresine göre sayılır.
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

// Aspire şablonu /health ve /alive uçlarını geliştirmede açar. /health diğer ortamlarda da kullanılır.
if (!app.Environment.IsDevelopment())
    app.MapHealthChecks("/health");

// Hazır olma kontrolü ayrıca SQL Server'a bağlanabilmeyi gerektirir.
app.MapGet("/ready", async (WorkshopDb db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect ? Results.Ok() : Results.StatusCode(503);
}).ExcludeFromDescription();

app.Run();

/// <summary>Entegrasyon testlerinin WebApplicationFactory ile API'nin giriş noktasına erişmesini sağlar.</summary>
public partial class Program { }
