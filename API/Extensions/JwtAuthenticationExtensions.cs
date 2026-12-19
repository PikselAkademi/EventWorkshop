using System.Security.Claims;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using EventWorkshop.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EventWorkshop.API.Extensions;

/// <summary>Token üretimi, Bearer doğrulaması ve rol tabanlı yetkilendirme ayarlarını birlikte kurar.</summary>
public static class JwtAuthenticationExtensions
{
    /// <summary>JWT üretimi ve doğrulamasının aynı imza anahtarını, düzenleyici ve hedef değerlerini kullanmasını sağlar.</summary>
    /// <param name="services">Kimlik doğrulama servislerinin kaydedileceği koleksiyon.</param>
    /// <param name="configuration">JWT anahtarının ve token ayarlarının okunduğu uygulama yapılandırması.</param>
    public static void AddWorkshopAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var encodedKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT anahtarı eksik. AppHost üzerinden başlatın.");
        var keyBytes = Convert.FromBase64String(encodedKey);
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("JWT anahtarı en az 32 bayt olmalı.");

        var signingKey = new SymmetricSecurityKey(keyBytes);
        var issuer = configuration["Jwt:Issuer"] ?? "EventWorkshop";
        var audience = configuration["Jwt:Audience"] ?? "EventWorkshop.API";
        var expiryMinutes = configuration.GetValue("Jwt:ExpireMinutes", 30);

        services.AddSingleton(new TokenService(issuer, audience, signingKey, expiryMinutes));
        services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();

        // JWT doğrulaması imzayı, tokenı veren uygulamayı, hedef API'yi ve son kullanma zamanını kontrol eder.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            // Claim adlarını JWT'deki biçimleriyle koru. Kimlik sub, rol ise role alanından okunur.
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new()
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                NameClaimType = "name",
                RoleClaimType = "role"
            };

            // İmza geçerli olsa bile hesabın aktifliğini ve rolünü veritabanındaki güncel durumla karşılaştır.
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<WorkshopDb>();
                    var tokenRole = context.Principal?.FindFirstValue("role");
                    var subject = context.Principal?.FindFirstValue("sub");

                    if (!int.TryParse(subject, out var accountId))
                    {
                        context.Fail("Hesap geçersiz.");
                        return;
                    }

                    var activeAccountMatches = await db.Accounts.AnyAsync(account =>
                        account.Id == accountId && account.IsActive && account.Role == tokenRole);

                    if (!activeAccountMatches)
                        context.Fail("Hesap geçersiz.");
                }
            };
        });

        services.AddAuthorization();
    }
}
