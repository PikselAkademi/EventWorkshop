using EventWorkshop.API.Constants;
using EventWorkshop.API.DTOs.Accounts;
using EventWorkshop.API.DTOs.Auth;
using EventWorkshop.API.Extensions;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using EventWorkshop.API.Services;
using EventWorkshop.ServiceDefaults;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Controllers;

/// <summary>Hesap açma, JWT ile oturum başlatma ve oturum sahibinin profilini okuma işlemlerini sunar.</summary>
[ApiController, Route("api/auth")]
public class AuthController(
    WorkshopDb db,
    IPasswordHasher<Account> passwordHasher,
    TokenService tokenService,
    ILogger<AuthController> logger) : ControllerBase
{
    /// <summary>Yeni bir kullanıcı hesabı oluşturur.</summary>
    /// <remarks>
    /// Anonim erişime açıktır. Yeni hesap aktif olarak ve <c>User</c> rolüyle açılır.
    /// E-posta karşılaştırmadan önce küçük harfe çevrilir.
    /// Bu çağrı profil döndürür. Erişim tokenı almak için ardından <c>POST /api/auth/login</c> çağrılır.
    /// </remarks>
    /// <param name="dto">Ad ve soyad, e-posta adresi ve 10–128 karakterlik parola.</param>
    /// <response code="201">Hesap oluşturuldu. Yanıt gövdesi yeni hesabın profilini içerir.</response>
    /// <response code="400">Zorunlu alan eksik veya alanlardan biri doğrulama kurallarına uymuyor.</response>
    /// <response code="409">E-posta adresi başka bir hesapta kayıtlı.</response>
    [HttpPost("register"), AllowAnonymous, ProducesResponseType<Profile>(201), ProducesResponseType(400), ProducesResponseType(409)]
    [EnableRateLimiting(RateLimitPolicies.AccountRegistration)]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var account = new Account
        {
            FullName = dto.FullName.Trim(),
            Email = dto.Email.Trim().ToLowerInvariant()
        };
        // Aynı parola tekrar kullanılsa bile her hesap için hasher yeni bir saklama değeri üretir.
        account.PasswordHash = passwordHasher.HashPassword(account, dto.Password);
        db.Accounts.Add(account);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // SQL Server'ın benzersizlik hatasını istemcinin anlayacağı bir HTTP yanıtına çevir.
            return Problem(statusCode: 409, title: "E-posta zaten kayıtlı.");
        }

        var profile = new Profile(account.Id, account.FullName, account.Email, account.Role, account.IsActive);
        return Created("/api/auth/me", profile);
    }

    /// <summary>E-posta ve parola ile JWT erişim tokenı alır.</summary>
    /// <remarks>
    /// Anonim erişime açıktır. Yanıttaki <c>accessToken</c> değerini Postman'in Bearer Token alanına
    /// girin veya korumalı çağrılarda <c>Authorization: Bearer &lt;accessToken&gt;</c> başlığıyla gönderin.
    /// Tokenın bitiş zamanı <c>expiresAt</c> alanında döner. Varsayılan geçerlilik süresi 30 dakikadır.
    /// </remarks>
    /// <param name="dto">Aktif hesabın e-posta adresi ve parolası.</param>
    /// <response code="200">Erişim tokenı ve geçerliliğinin sona ereceği UTC zamanı döndü.</response>
    /// <response code="400">E-posta veya parola alanı eksik ya da geçersiz.</response>
    /// <response code="401">E-posta veya parola hatalı ya da hesap devre dışı.</response>
    [HttpPost("login"), AllowAnonymous, ProducesResponseType<TokenResult>(200), ProducesResponseType(400), ProducesResponseType(401)]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        using var span = Signals.Source.StartActivity("auth.login");

        var email = dto.Email.Trim().ToLowerInvariant();
        var account = await db.Accounts.SingleOrDefaultAsync(candidate => candidate.Email == email);

        // Bu üç durumda da ayrıntı vermeden aynı 401 yanıtı döner.
        if (account is null ||
            !account.IsActive ||
            passwordHasher.VerifyHashedPassword(account, account.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
        {
            Signals.Logins.Add(1, new KeyValuePair<string, object?>("result", "failed"));
            logger.LogWarning("Oturum açma reddedildi");
            return Unauthorized();
        }

        Signals.Logins.Add(1, new KeyValuePair<string, object?>("result", "success"));
        logger.LogInformation("Oturum açıldı. Rol {Role}", account.Role);

        var token = tokenService.Issue(account);
        return Ok(token);
    }

    /// <summary>Oturum sahibinin profilini getirir.</summary>
    /// <remarks>
    /// Hesap, Bearer tokenındaki kimlikten belirlenir. Profil hesap kimliğini,
    /// ad ve soyadı, e-postayı, rolü ve aktiflik durumunu içerir.
    /// </remarks>
    /// <response code="200">Oturum sahibinin profili döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    [HttpGet("me"), Authorize]
    public Task<Profile> Me()
    {
        var accountId = User.AccountId();

        return db.Accounts
            .Where(account => account.Id == accountId)
            .PublicFields()
            .SingleAsync();
    }
}
