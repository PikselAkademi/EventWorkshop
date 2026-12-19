using EventWorkshop.API.Models.Entities;
using EventWorkshop.API.Services;
using Xunit;

namespace EventWorkshop.Tests;

/// <summary>Katılımcı kaydı kurallarını HTTP sunucusu ve veritabanı gerektirmeden sınar.</summary>
public class RegistrationTests
{
    // xUnit her InlineData satırını ayrı bir test örneği olarak çalıştırır.
    // Sütunlar sırayla mevcut kayıt sayısı, mükerrer kayıt, aktiflik, başlangıca kalan saat ve beklenen hatadır.
    /// <summary>Her senaryo için kayıt denemesinin beklenen iş kuralı sonucunu verdiğini doğrular.</summary>
    [Theory]
    // Kapasite 10 iken 9 kayıt kabul edilir. 10 ve üzeri dolu sayılır.
    [InlineData(0, false, true, 1, null)]
    [InlineData(9, false, true, 1, null)]
    [InlineData(10, false, true, 1, "Kontenjan dolu.")]
    [InlineData(11, false, true, 1, "Kontenjan dolu.")]
    [InlineData(1, true, true, 1, "Zaten kayıtlısınız.")]
    [InlineData(1, false, false, 1, "Etkinlik pasif.")]
    // Tam başlangıç anında ve sonrasında yeni kayıt alınamaz.
    [InlineData(0, false, true, 0, "Etkinlik başladı.")]
    [InlineData(0, false, true, -1, "Etkinlik başladı.")]
    public void CheckRules(int count, bool duplicate, bool active, int offset, string? expected)
    {
        // Başlangıç ve kontrol zamanı aynı referanstan hesaplanır. Offset 0 tam başlangıç anıdır.
        var now = DateTimeOffset.UtcNow;
        var item = new Event
        {
            Title = "Test",
            Location = "Online",
            Capacity = 10,
            StartDate = now.AddHours(offset),
            IsActive = active
        };

        // null, kayıt kuralına takılmadan devam edilebileceği anlamına gelir.
        Assert.Equal(expected, RegistrationService.Check(item, count, duplicate, now));
    }
}
