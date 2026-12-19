using System.ComponentModel.DataAnnotations;
using EventWorkshop.API.Models.Entities;

namespace EventWorkshop.API.DTOs.Events;

/// <summary>Etkinlik oluşturma ve güncelleme isteklerinin gövdesi.</summary>
/// <param name="CategoryId"><c>GET /api/categories</c> ile alınan kategori kimliği.</param>
/// <param name="Title">Etkinliğin 3–150 karakterlik başlığı.</param>
/// <param name="Location">Etkinliğin yapılacağı yer. En fazla 180 karakter.</param>
/// <param name="StartDate">UTC veya ofset içeren ISO 8601 biçiminde başlangıç tarihi ve saati.</param>
/// <param name="EndDate">Başlangıçtan sonra gelen bitiş tarihi ve saati.</param>
/// <param name="Capacity">Katılımcı üst sınırı. 1–100000 arası tam sayı.</param>
/// <param name="Description">İsteğe bağlı açıklama. En fazla 2000 karakter.</param>
/// <param name="IsActive">Etkinliğin aktiflik durumu. Varsayılan <c>true</c>.</param>
public record EventDto(
    [Range(1, int.MaxValue)] int CategoryId,
    [Required, StringLength(150, MinimumLength = 3)] string Title,
    [Required, MaxLength(180)] string Location,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    [Range(1, 100000)] int Capacity,
    [MaxLength(2000)] string? Description = null,
    bool IsActive = true) : IValidatableObject
{
    /// <summary>Başlangıç ve bitiş alanlarını birlikte doğrular.</summary>
    /// <param name="context">ASP.NET Core'un nesne doğrulaması için verdiği bağlam.</param>
    /// <returns>Başlangıç eksikse veya bitiş başlangıçtan sonra değilse bitiş alanına ait hata. Geçerli tarihlerde sonuç boştur.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        // Tek tek alan kuralları yeterli olmadığında başlangıç ve bitiş birlikte değerlendirilir.
        if (StartDate == default || EndDate <= StartDate)
            yield return new("Bitiş başlangıçtan sonra olmalı.", [nameof(EndDate)]);
    }

    /// <summary>İstekten gelen düzenlenebilir alanları takip edilen veya yeni bir etkinliğe aktarır.</summary>
    /// <param name="e">Güncellenecek etkinlik nesnesi.</param>
    public void Apply(Event e)
    {
        // POST ve PUT aynı alanları yazar. Kimlik ve oluşturan hesap istek gövdesinden alınmaz.
        e.Title = Title.Trim();
        e.Location = Location.Trim();
        e.CategoryId = CategoryId;
        e.Description = Description ?? "";
        e.StartDate = StartDate;
        e.EndDate = EndDate;
        e.Capacity = Capacity;
        e.IsActive = IsActive;
    }
}
