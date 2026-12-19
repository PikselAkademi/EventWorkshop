namespace EventWorkshop.API.DTOs.Registrations;

/// <summary>Bir katılımcının etkinlik kaydı.</summary>
/// <param name="Id">Katılımcı kaydının kimliği. Kayıt iptalinde bu değer kullanılır.</param>
/// <param name="EventId">Kayıt olunan etkinliğin kimliği.</param>
/// <param name="Title">Kayıt olunan etkinliğin başlığı.</param>
/// <param name="CreatedAt">Kaydın oluşturulduğu UTC zamanı.</param>
public record Booking(int Id, int EventId, string Title, DateTimeOffset CreatedAt);
