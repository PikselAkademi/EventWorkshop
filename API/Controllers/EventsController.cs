using System.ComponentModel.DataAnnotations;
using System.Data;
using EventWorkshop.API.Constants;
using EventWorkshop.API.DTOs.Events;
using EventWorkshop.API.Extensions;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Controllers;

/// <summary>Etkinlik kataloğunu ve yöneticinin etkinlik yönetimi işlemlerini sunar.</summary>
[ApiController, Route("api/events")]
public class EventsController(WorkshopDb db) : ControllerBase
{
    /// <summary>Etkinlikleri filtreleyerek sayfalar halinde listeler.</summary>
    /// <remarks>
    /// Anonim erişime açıktır. Filtreler birlikte uygulanır ve sonuçlar etkinlik kimliğine göre artan sırada döner.
    /// Örnek çağrı <c>GET /api/events?categoryId=1&amp;search=Workshop&amp;page=1&amp;pageSize=10</c>.
    /// Eşleşme yoksa veya istenen sayfa boşsa <c>[]</c> döner.
    /// </remarks>
    /// <param name="categoryId">İsteğe bağlı kategori kimliği. Boş bırakılırsa tüm kategoriler taranır.</param>
    /// <param name="search">İsteğe bağlı başlık araması. Başlığın içinde geçen metinle eşleşir.</param>
    /// <param name="isActive"><c>true</c> aktif, <c>false</c> pasif etkinlikleri getirir. Varsayılan <c>true</c>.</param>
    /// <param name="page">1–100000 arası sayfa numarası. Varsayılan 1.</param>
    /// <param name="pageSize">1–100 arası sayfa boyutu. Varsayılan 10.</param>
    /// <response code="200">İstenen sayfadaki etkinlikler ve güncel katılımcı sayıları döndü.</response>
    /// <response code="400">Sorgu parametrelerinden biri geçersiz.</response>
    [HttpGet, AllowAnonymous, ProducesResponseType<List<EventView>>(200), ProducesResponseType(400)]
    public Task<List<EventView>> List(
        int? categoryId,
        string? search,
        bool isActive = true,
        [Range(1, 100000)] int page = 1,
        [Range(1, 100)] int pageSize = 10)
    {
        // Filtreler sorguya sırayla eklenir. ToListAsync çağrısına kadar SQL çalıştırılmaz.
        var events = db.Events.Where(workshopEvent => workshopEvent.IsActive == isActive);

        if (categoryId.HasValue)
            events = events.Where(workshopEvent => workshopEvent.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(search))
            events = events.Where(workshopEvent => workshopEvent.Title.Contains(search));

        // Sayfalama öncesi sabit sıralama, aynı filtreyle hangi kayıtların hangi sayfada yer aldığını belirler.
        var eventsOnPage = events
            .OrderBy(workshopEvent => workshopEvent.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        return SelectEventViews(eventsOnPage).ToListAsync();
    }

    /// <summary>Etkinlik ve kontenjan bilgisini getirir.</summary>
    /// <remarks>
    /// Anonim erişime açıktır. Aktif ve pasif etkinlikler kimlikleriyle sorgulanabilir.
    /// Boş yer sayısı, <c>capacity</c> değerinden <c>registered</c> çıkarılarak bulunur.
    /// Etkinliğin kayıt kabul etmesi için ayrıca aktif olması ve henüz başlamamış olması gerekir.
    /// </remarks>
    /// <param name="id">Etkinliğin kimliği.</param>
    /// <response code="200">Etkinlik, kategorisi ve kontenjan bilgisi döndü.</response>
    /// <response code="404">Bu kimlikle eşleşen etkinlik bulunamadı.</response>
    [HttpGet("{id:int}"), AllowAnonymous, ProducesResponseType<EventView>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Get(int id)
    {
        var matchingEvents = db.Events.Where(workshopEvent => workshopEvent.Id == id);
        var eventView = await SelectEventViews(matchingEvents).SingleOrDefaultAsync();
        return eventView is null ? NotFound() : Ok(eventView);
    }

    /// <summary>Etkinlik oluşturur.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Kategori kimliğini <c>GET /api/categories</c> yanıtından alın.
    /// Başlangıç ve bitiş tarihlerini UTC veya saat dilimi ofseti içeren ISO 8601 metni olarak gönderin.
    /// Bitiş başlangıçtan sonra olmalı, kapasite 1–100000 aralığında olmalıdır.
    /// <c>isActive</c> gönderilmezse etkinlik aktif olarak açılır.
    ///
    /// Örnek JSON gövdesi
    /// <code>
    /// {
    ///   "categoryId": 1,
    ///   "title": "API Workshop",
    ///   "location": "Antalya",
    ///   "startDate": "2027-06-15T10:00:00+03:00",
    ///   "endDate": "2027-06-15T14:00:00+03:00",
    ///   "capacity": 30
    /// }
    /// </code>
    /// </remarks>
    /// <param name="dto">Kategori, başlık, konum, tarihler ve kapasite ile isteğe bağlı açıklama ve aktiflik durumu.</param>
    /// <response code="201">Etkinlik oluşturuldu. <c>Location</c> başlığı etkinliğin detay adresini içerir.</response>
    /// <response code="400">Kategori bulunamadı veya gönderilen alanlardan biri geçersiz.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    [HttpPost, Authorize(Roles = Roles.Admin), ProducesResponseType<EventView>(201), ProducesResponseType(400)]
    public async Task<IActionResult> Create(EventDto dto)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return Problem(statusCode: 400, title: "Kategori bulunamadı.");

        var workshopEvent = new Event
        {
            Title = dto.Title,
            Location = dto.Location,
            CreatedById = User.AccountId()
        };
        dto.Apply(workshopEvent);
        db.Events.Add(workshopEvent);
        await db.SaveChangesAsync();

        // Oluşturma ve detay yanıtları aynı projeksiyonu kullanır. Kategori adı ve kayıt sayısı sorguda hesaplanır.
        var createdEvent = db.Events.Where(candidate => candidate.Id == workshopEvent.Id);
        var eventView = await SelectEventViews(createdEvent).SingleAsync();
        return CreatedAtAction(nameof(Get), new { id = workshopEvent.Id }, eventView);
    }

    /// <summary>Etkinliğin düzenlenebilir alanlarını günceller.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Değişmesini istemediğiniz düzenlenebilir alanların mevcut değerlerini de
    /// gövdede gönderin. <c>description</c> atlanırsa boş metin, <c>isActive</c> atlanırsa <c>true</c> kaydedilir.
    /// Kapasite, mevcut katılımcı kaydı sayısının altına indirilemez.
    /// </remarks>
    /// <param name="id">Güncellenecek etkinliğin kimliği.</param>
    /// <param name="dto">Etkinliğin düzenlenebilir alanlarının yeni değerleri.</param>
    /// <response code="204">Etkinlik güncellendi. Yanıt gövdesi boş.</response>
    /// <response code="400">Kategori bulunamadı veya gönderilen alanlardan biri geçersiz.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen etkinlik bulunamadı.</response>
    /// <response code="409">Yeni kapasite, mevcut katılımcı kaydı sayısından düşük.</response>
    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin), ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, EventDto dto)
    {
        // Kapasite kontrolü ile güncelleme, eşzamanlı kayıtlar sırasında aynı işlem içinde yapılır.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var workshopEvent = await db.Events.FindAsync(id);
        if (workshopEvent is null)
            return NotFound();

        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return BadRequest();

        var registrationCount = await db.Registrations.CountAsync(registration => registration.EventId == id);
        if (dto.Capacity < registrationCount)
            return Conflict();

        dto.Apply(workshopEvent);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>Etkinliği ve bağlı katılımcı kayıtlarını siler.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Etkinlik silindiğinde o etkinliğe ait katılımcı kayıtları da silinir.
    /// Etkinliği pasif duruma almak için güncelleme çağrısında <c>isActive</c> değerini <c>false</c> gönderin.
    /// </remarks>
    /// <param name="id">Silinecek etkinliğin kimliği.</param>
    /// <response code="204">Etkinlik silindi. Yanıt gövdesi boş.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen etkinlik bulunamadı.</response>
    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Admin), ProducesResponseType(204), ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id)
    {
        // ExecuteDeleteAsync, entity yüklemeden SQL DELETE çalıştırır ve etkilenen satır sayısını döndürür.
        var deletedCount = await db.Events
            .Where(workshopEvent => workshopEvent.Id == id)
            .ExecuteDeleteAsync();

        return deletedCount == 0 ? NotFound() : NoContent();
    }

    /// <summary>Etkinlik sorgusunu kategori adı ve güncel kayıt sayısını içeren yanıt modeline dönüştürür.</summary>
    /// <remarks>Sorgu henüz çalıştırılmaz. Listeleme ve detay işlemleri aynı alanları veritabanından seçer.</remarks>
    private static IQueryable<EventView> SelectEventViews(IQueryable<Event> events) =>
        events.Select(workshopEvent => new EventView(
            workshopEvent.Id,
            workshopEvent.Title,
            workshopEvent.Location,
            workshopEvent.Description,
            workshopEvent.CategoryId,
            workshopEvent.Category.Name,
            workshopEvent.StartDate,
            workshopEvent.EndDate,
            workshopEvent.Capacity,
            workshopEvent.Registrations.Count,
            workshopEvent.IsActive));
}
