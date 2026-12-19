using EventWorkshop.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace EventWorkshop.Tests;

/// <summary>SQL Server migration'ları ile uygulamanın güncel EF Core modeli arasındaki uyumu denetler.</summary>
public class MigrationTests
{
    /// <summary>Bekleyen model değişikliği olmadığını ve SQL betiğinin beklenen tablo ile indeksi içerdiğini doğrular.</summary>
    [Fact]
    public void SqlServerMigrationContainsConstraints()
    {
        // Tasarım zamanı fabrikası SQL Server modelini yükler. Test veritabanı bağlantısı açmaz.
        using var db = new DesignFactory().CreateDbContext([]);

        // Güncel model, son migration'ın model anlık görüntüsüyle eşleşmelidir.
        Assert.False(db.Database.HasPendingModelChanges());

        // Betiği bellekte üret. Hesap tablosunun ve çift kaydı önleyen benzersiz indeksin SQL'e yazıldığını doğrula.
        var sql = db.GetService<IMigrator>().GenerateScript();
        Assert.Contains("CREATE TABLE [Accounts]", sql);
        Assert.Contains("UNIQUE INDEX [IX_Registrations_EventId_AccountId]", sql);
    }
}
