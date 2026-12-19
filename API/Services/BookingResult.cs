using EventWorkshop.API.DTOs.Registrations;

namespace EventWorkshop.API.Services;

/// <summary>Katılımcı kaydı denemesinin sonucunu controller'a taşır.</summary>
/// <remarks>Her iki alan da boşsa istenen etkinlik bulunamamıştır.</remarks>
/// <param name="Value">Başarıyla oluşturulan katılımcı kaydı.</param>
/// <param name="Error">Kayıt engellendiyse ihlal edilen iş kuralının açıklaması.</param>
public record BookingResult(Booking? Value, string? Error);
