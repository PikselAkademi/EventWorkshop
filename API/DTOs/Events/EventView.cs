namespace EventWorkshop.API.DTOs.Events;

/// <summary>Etkinliğin katalog bilgileri ve güncel kontenjan durumu.</summary>
/// <param name="Id">Etkinliğin kimliği.</param>
/// <param name="Title">Etkinliğin başlığı.</param>
/// <param name="Location">Etkinliğin yapılacağı yer.</param>
/// <param name="Description">Etkinliğin açıklaması. Açıklama yoksa boş metin döner.</param>
/// <param name="CategoryId">Kategorinin kimliği.</param>
/// <param name="Category">Kategorinin görünen adı.</param>
/// <param name="StartDate">Etkinliğin başlangıç tarihi ve saati.</param>
/// <param name="EndDate">Etkinliğin bitiş tarihi ve saati.</param>
/// <param name="Capacity">Toplam katılımcı kapasitesi.</param>
/// <param name="Registered">Etkinliğe ait güncel katılımcı kaydı sayısı.</param>
/// <param name="IsActive">Etkinliğin aktif olup olmadığı.</param>
public record EventView(int Id, string Title, string Location, string Description, int CategoryId, string Category,
    DateTimeOffset StartDate, DateTimeOffset EndDate, int Capacity, int Registered, bool IsActive);
