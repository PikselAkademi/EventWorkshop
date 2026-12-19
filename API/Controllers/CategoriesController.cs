using EventWorkshop.API.Constants;
using EventWorkshop.API.DTOs.Categories;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Data;

namespace EventWorkshop.API.Controllers;

/// <summary>Etkinlik kategorilerini listeler ve yöneticinin kategorileri düzenlemesini sağlar.</summary>
[ApiController, Route("api/categories")]
public class CategoriesController(WorkshopDb db) : ControllerBase
{

    private readonly IDistributedCache cache;
    /// <summary>Kategorileri listeler.</summary>
    /// <remarks>
    /// Anonim erişime açıktır. Kategoriler kimliğe göre artan sırada döner.
    /// Yanıttaki <c>id</c> değerini etkinlikleri filtrelerken, oluştururken veya güncellerken
    /// <c>categoryId</c> olarak kullanın.
    /// </remarks>
    /// <response code="200">Kategori kimlikleri ve adları döndü.</response>
    [HttpGet, AllowAnonymous]
    public Task<List<Category>> List()
    {
        // Bu sorgudan dönen kategoriler güncellenmeyeceği için EF Core değişiklik takibi yapmaz.
        return db.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .ToListAsync();
    }

    /// <summary>Bir kategorinin kimliğini ve adını getirir.</summary>
    /// <param name="id">Getirilecek kategorinin kimliği.</param>
    /// <response code="200">Kategori döndü.</response>
    /// <response code="404">Bu kimlikle eşleşen kategori bulunamadı.</response>
    [HttpGet("{id:int}"), AllowAnonymous, ProducesResponseType<Category>(200), ProducesResponseType(404)]
    public async Task<IActionResult> Get(int id)
    {
        var category = await db.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(category => category.Id == id);

        return category is null ? NotFound() : Ok(category);
    }

    /// <summary>Etkinliklerde kullanılabilecek yeni bir kategori oluşturur.</summary>
    /// <remarks>
    /// <c>Admin</c> rolü gerekir. Örnek istek gövdesi <c>{"name":"Mobil Geliştirme"}</c>.
    /// Yanıttaki <c>id</c> değerini etkinlik oluştururken <c>categoryId</c> olarak kullanın.
    /// </remarks>
    /// <param name="dto">Yeni kategorinin adı.</param>
    /// <response code="201">Kategori oluşturuldu. <c>Location</c> başlığı kategori detay adresini içerir.</response>
    /// <response code="400">Kategori adı boş veya 80 karakterden uzun.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    [HttpPost, Authorize(Roles = Roles.Admin), ProducesResponseType<Category>(201), ProducesResponseType(400)]
    public async Task<IActionResult> Create(CategoryDto dto)
    {
        var category = new Category { Name = dto.Name.Trim() };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = category.Id }, category);
    }

    /// <summary>Mevcut kategorinin adını değiştirir.</summary>
    /// <remarks><c>Admin</c> rolü gerekir. Etkinlikler aynı kategori kimliğiyle bağlı kalır.</remarks>
    /// <param name="id">Güncellenecek kategorinin kimliği.</param>
    /// <param name="dto">Görünen adın yeni değeri.</param>
    /// <response code="204">Kategori adı kaydedildi. Yanıt gövdesi boş.</response>
    /// <response code="400">Kategori adı boş veya 80 karakterden uzun.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen kategori bulunamadı.</response>
    [HttpPut("{id:int}"), Authorize(Roles = Roles.Admin), ProducesResponseType(204), ProducesResponseType(400), ProducesResponseType(404)]
    public async Task<IActionResult> Update(int id, CategoryDto dto)
    {
        var name = dto.Name.Trim();
        var updatedCount = await db.Categories
            .Where(category => category.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(category => category.Name, name));

        return updatedCount == 0 ? NotFound() : NoContent();
    }

    /// <summary>Herhangi bir etkinliğe bağlı olmayan kategoriyi siler.</summary>
    /// <remarks><c>Admin</c> rolü gerekir. Aktif ve pasif etkinlikler kategori silmeyi engeller.</remarks>
    /// <param name="id">Silinecek kategorinin kimliği.</param>
    /// <response code="204">Kategori silindi. Yanıt gövdesi boş.</response>
    /// <response code="401">Geçerli bir oturum bulunamadı.</response>
    /// <response code="403">Oturum sahibinin Admin rolü yok.</response>
    /// <response code="404">Bu kimlikle eşleşen kategori bulunamadı.</response>
    /// <response code="409">En az bir etkinlik bu kategoriye bağlı.</response>
    [HttpDelete("{id:int}"), Authorize(Roles = Roles.Admin), ProducesResponseType(204), ProducesResponseType(404), ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id)
    {
        // Mevcut ilişkide kategori silinirse etkinlikler de silinir. Etkinlik kontrolünü aynı SQL komutunda yap.
        // Serializable, kontrol edilen kategoriye işlem bitmeden yeni etkinlik bağlanmasını engeller.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var deletedCount = await db.Categories
            .Where(category => category.Id == id &&
                !db.Events.Any(workshopEvent => workshopEvent.CategoryId == category.Id))
            .ExecuteDeleteAsync();

        if (deletedCount > 0)
        {
            await transaction.CommitAsync();
            return NoContent();
        }

        var categoryExists = await db.Categories.AnyAsync(category => category.Id == id);
        if (categoryExists)
            return Problem(statusCode: 409, title: "Kategori etkinliklerde kullanılıyor.");

        return NotFound();
    }
}
