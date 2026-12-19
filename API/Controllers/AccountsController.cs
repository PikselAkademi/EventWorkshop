using EventWorkshop.API.Constants;
using EventWorkshop.API.DTOs.Accounts;
using EventWorkshop.API.Extensions;
using EventWorkshop.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Controllers;

/// <summary>Yöneticinin hesap profillerini incelemesini ve hesapların aktiflik durumunu yönetmesini sağlar.</summary>
[ApiController, Route("api/accounts"), Authorize(Roles = Roles.Admin)]
public class AccountsController(WorkshopDb db) : ControllerBase
{
    /// <summary>Hesapları parola bilgisi olmadan listeler.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Aktif ve pasif hesaplar kimlik numarasına göre artan sırada döner.
    /// Her satır kimlik, ad ve soyad, e-posta, rol ve aktiflik durumunu içerir.
    /// </remarks>
    /// <response code="200">Hesap profilleri döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    [HttpGet]
    public Task<List<Profile>> List()
    {
        return db.Accounts
            .OrderBy(account => account.Id)
            .PublicFields()
            .ToListAsync();
    }

    /// <summary>Hesap profilini getirir.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Pasif hesapların profilleri de bu uçtan okunabilir.
    /// Kendi profilini okumak için <c>GET /api/auth/me</c> çağrılabilir.
    /// </remarks>
    /// <param name="id">Profili getirilecek hesabın kimliği.</param>
    /// <response code="200">İstenen hesabın profili döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen hesap bulunamadı.</response>
    [HttpGet("{id:int}"), ProducesResponseType<Profile>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Get(int id)
    {
        var profile = await db.Accounts
            .Where(account => account.Id == id)
            .PublicFields()
            .SingleOrDefaultAsync();

        return profile is null ? NotFound() : Ok(profile);
    }

    /// <summary>Başka bir hesabı etkinleştirir veya devre dışı bırakır.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Hesabı kapatmak için <c>{"isActive":false}</c>,
    /// yeniden açmak için <c>{"isActive":true}</c> gönderin. Pasif hesap giriş yapamaz
    /// ve önceden verilmiş tokenı korumalı uçlarda kabul edilmez.
    /// </remarks>
    /// <param name="id">Durumu değiştirilecek hesabın kimliği.</param>
    /// <param name="dto">Hesabın yeni aktiflik durumu.</param>
    /// <response code="204">Durum kaydedildi. Yanıt gövdesi boş.</response>
    /// <response code="400"><c>isActive</c> alanı eksik veya geçersiz.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen hesap bulunamadı.</response>
    /// <response code="409">Yönetici kendi hesabının durumunu değiştirmeye çalıştı.</response>
    [HttpPatch("{id:int}/status"), ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Status(int id, StatusDto dto)
    {
        // Yönetici kendi oturumunu etkileyen bir durum değişikliği yapamaz.
        if (id == User.AccountId())
            return Problem(statusCode: 409, title: "Kendi durumunuzu değiştiremezsiniz.");

        var account = await db.Accounts.FindAsync(id);
        if (account is null)
            return NotFound();

        // ApiController, zorunlu IsActive alanı boşsa action çalışmadan önce isteği reddeder.
        account.IsActive = dto.IsActive!.Value;
        await db.SaveChangesAsync();

        return NoContent();
    }
}
