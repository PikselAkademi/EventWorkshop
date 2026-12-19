using EventWorkshop.API.Constants;
using EventWorkshop.API.DTOs.Registrations;
using EventWorkshop.API.Extensions;
using EventWorkshop.API.Models;
using EventWorkshop.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Controllers;

/// <summary>Etkinliğe katılım, kayıt iptali ve yöneticiye açık katılımcı listesi işlemlerini sunar.</summary>
[Authorize, ApiController, Route("api")]
public class RegistrationsController(WorkshopDb db, RegistrationService service) : ControllerBase
{
    /// <summary>Oturum sahibini etkinliğe kaydeder.</summary>
    /// <remarks>
    /// Bearer token gerekir. Hesap token üzerinden belirlenir ve istek gövdesi gerekmez.
    /// Etkinlik aktif olmalı, henüz başlamamış olmalı ve boş kontenjanı bulunmalıdır.
    /// Başarılı yanıttaki <c>id</c>, iptal çağrısında kullanılacak kayıt kimliğidir.
    /// </remarks>
    /// <param name="eventId">Kayıt olunacak etkinliğin kimliği.</param>
    /// <response code="201">Katılımcı kaydı oluşturuldu ve kayıt bilgisi döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="404">Bu kimlikle eşleşen etkinlik bulunamadı.</response>
    /// <response code="409">Etkinlik pasif, başlamış veya dolu ya da bu hesap zaten kayıtlı.</response>
    [HttpPost("events/{eventId:int}/registrations"), ProducesResponseType<Booking>(201), ProducesResponseType(404), ProducesResponseType(409)]
    [EnableRateLimiting(RateLimitPolicies.RegistrationChanges)]
    public async Task<IActionResult> Create(int eventId)
    {
        var accountId = User.AccountId();
        var result = await service.Book(eventId, accountId);

        // Bir kayıt kuralı ihlal edildiyse 409 dön. Etkinlik bulunamadıysa servis kayıt da hata da döndürmez.
        if (result.Error != null)
            return Problem(statusCode: 409, title: result.Error);

        var booking = result.Value;
        if (booking is null)
            return NotFound();

        return Created($"/api/registrations/{booking.Id}", booking);
    }

    /// <summary>Yalnızca kendi kayıtlarınızı getirir.</summary>
    /// <remarks>
    /// Bearer token gerekir. Liste kayıt kimliğini, etkinlik kimliğini, etkinlik başlığını ve kayıt zamanını içerir.
    /// Oturum sahibinin kaydı yoksa <c>[]</c> döner.
    /// </remarks>
    /// <response code="200">Oturum sahibinin kayıtları döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    [HttpGet("registrations/me")]
    public Task<List<Booking>> Mine()
    {
        var accountId = User.AccountId();

        return db.Registrations
            .Where(registration => registration.AccountId == accountId)
            .Select(registration => new Booking(
                registration.Id, registration.EventId, registration.Event.Title, registration.CreatedAt))
            .ToListAsync();
    }

    /// <summary>Oturum sahibinin etkinlik kaydını iptal eder.</summary>
    /// <remarks>
    /// Bearer token gerekir. <c>id</c> olarak etkinlik kimliği yerine kayıt oluşturma yanıtındaki veya
    /// <c>GET /api/registrations/me</c> listesindeki kayıt kimliğini gönderin.
    /// Başka bir hesaba ait kayıt için de <c>404</c> döner.
    /// </remarks>
    /// <param name="id">İptal edilecek katılımcı kaydının kimliği.</param>
    /// <response code="204">Kayıt iptal edildi. Yanıt gövdesi boş.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="404">Oturum sahibine ait bu kimlikle eşleşen kayıt bulunamadı.</response>
    [HttpDelete("registrations/{id:int}"), ProducesResponseType(204), ProducesResponseType(404)]
    [EnableRateLimiting(RateLimitPolicies.RegistrationChanges)]
    public async Task<IActionResult> Cancel(int id)
    {
        // Sahiplik, silme sorgusunun parçasıdır. Başkasının kaydı sorguyla eşleşmez.
        var accountId = User.AccountId();
        var deletedCount = await db.Registrations
            .Where(registration => registration.Id == id && registration.AccountId == accountId)
            .ExecuteDeleteAsync();

        return deletedCount == 1 ? NoContent() : NotFound();
    }

    /// <summary>Etkinliğe kayıtlı katılımcıları listeler.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Her kayıt <c>id</c>, <c>fullName</c>, <c>email</c> ve <c>createdAt</c> alanlarını içerir.
    /// Etkinlik var ve kayıtlı katılımcı yoksa <c>[]</c> döner.
    /// </remarks>
    /// <param name="eventId">Katılımcıları listelenecek etkinliğin kimliği.</param>
    /// <response code="200">Etkinliğin katılımcı listesi döndü.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen etkinlik bulunamadı.</response>
    [Authorize(Roles = Roles.Admin), HttpGet("events/{eventId:int}/registrations"), ProducesResponseType(404)]
    public async Task<IActionResult> Participants(int eventId)
    {
        if (!await db.Events.AnyAsync(e => e.Id == eventId))
            return NotFound();

        var participants = await db.Registrations
            .Where(registration => registration.EventId == eventId)
            .Select(registration => new
            {
                registration.Id,
                registration.Account.FullName,
                registration.Account.Email,
                registration.CreatedAt
            })
            .ToListAsync();

        return Ok(participants);
    }
}
