using System.Data;
using EventWorkshop.API.DTOs.Registrations;
using EventWorkshop.API.Models;
using EventWorkshop.API.Models.Entities;
using EventWorkshop.ServiceDefaults;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Services;

/// <summary>Etkinliğe katılım kurallarını uygular ve kontenjanı koruyarak katılımcı kaydı oluşturur.</summary>
public class RegistrationService(WorkshopDb db, ILogger<RegistrationService> logger)
{
    /// <summary>Bir hesabın etkinliğe kaydolmasına engel olan ilk iş kuralını belirler.</summary>
    /// <param name="item">Kayıt olunacak etkinlik.</param>
    /// <param name="count">Etkinliğin mevcut katılımcı sayısı.</param>
    /// <param name="duplicate">Hesabın bu etkinliğe daha önce kaydolup kaydolmadığı.</param>
    /// <param name="now">Etkinliğin başlangıç zamanıyla karşılaştırılacak an.</param>
    /// <returns>Kayıt engelinin açıklaması veya kayıt yapılabiliyorsa <c>null</c>.</returns>
    public static string? Check(Event item, int count, bool duplicate, DateTimeOffset now)
    {
        // Kararı verilen veri ve zamandan üretmek, kuralları veritabanı olmadan test etmeyi sağlar.
        if (!item.IsActive)
            return "Etkinlik pasif.";

        if (item.StartDate <= now)
            return "Etkinlik başladı.";

        if (duplicate)
            return "Zaten kayıtlısınız.";

        if (count >= item.Capacity)
            return "Kontenjan dolu.";

        return null;
    }

    /// <summary>Etkinliği bulur, kayıt kurallarını denetler ve uygun hesap için kaydı tamamlar.</summary>
    /// <remarks>Kontrol ve kayıt aynı veritabanı işlemi içinde yapılır. HTTP yanıtını çağıran controller belirler.</remarks>
    /// <param name="eventId">Kayıt olunacak etkinliğin kimliği.</param>
    /// <param name="accountId">Etkinliğe katılacak hesabın kimliği.</param>
    /// <returns>Kayıt bilgisi, iş kuralı hatası veya etkinliğin bulunamadığını ifade eden boş sonuç.</returns>
    public async Task<BookingResult> Book(int eventId, int accountId)
    {
        using var span = Signals.Source.StartActivity("registration.create");
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        // SQL Server'da etkinlik satırının kilidi işlem bitene kadar tutulur.
        // Böylece aynı etkinliğe kayıt olan iki istek son boş yeri birlikte alamaz.
        var workshopEvent = db.Database.IsSqlServer()
            ? await db.Events
                .FromSqlInterpolated($"SELECT * FROM [Events] WITH (UPDLOCK, HOLDLOCK) WHERE Id = {eventId}")
                .SingleOrDefaultAsync()
            : await db.Events.FindAsync(eventId);

        if (workshopEvent is null)
            return new BookingResult(Value: null, Error: null);

        // Kapasite ve mükerrer kayıt kontrolleri, yalnızca bu etkinliğe ait satırlara bakar.
        var eventRegistrations = db.Registrations.Where(entry => entry.EventId == eventId);
        var registrationCount = await eventRegistrations.CountAsync();
        var alreadyRegistered = await eventRegistrations.AnyAsync(entry => entry.AccountId == accountId);

        var error = Check(workshopEvent, registrationCount, alreadyRegistered, DateTimeOffset.UtcNow);
        if (error != null)
        {
            logger.LogWarning("Etkinlik {EventId} kayıt reddi: {Reason}", eventId, error);
            Signals.Registrations.Add(1, new KeyValuePair<string, object?>("result", "rejected"));
            return new BookingResult(Value: null, Error: error);
        }

        var registration = new Registration { AccountId = accountId, EventId = eventId };
        db.Registrations.Add(registration);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        Signals.Registrations.Add(1, new KeyValuePair<string, object?>("result", "success"));
        logger.LogInformation("Etkinlik {EventId} kayıt {RegistrationId} oluştu", eventId, registration.Id);

        var booking = new Booking(registration.Id, eventId, workshopEvent.Title, registration.CreatedAt);
        return new BookingResult(booking, Error: null);
    }
}
