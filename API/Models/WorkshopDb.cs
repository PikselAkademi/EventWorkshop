using EventWorkshop.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventWorkshop.API.Models;

/// <summary>EF Core sorgularına, değişiklik takibine ve workshop veritabanı modeline giriş noktası.</summary>
/// <param name="options">Kullanılan veritabanı sağlayıcısını ve bağlantı ayarlarını belirleyen seçenekler.</param>
public class WorkshopDb(DbContextOptions<WorkshopDb> options) : DbContext(options)
{
    /// <summary>Kullanıcı hesabı sorguları ve değişiklikleri.</summary>
    public DbSet<Account> Accounts => Set<Account>();

    /// <summary>Kategori sorguları ve değişiklikleri.</summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>Etkinlik kataloğu sorguları ve değişiklikleri.</summary>
    public DbSet<Event> Events => Set<Event>();

    /// <summary>Katılımcı kaydı sorguları ve değişiklikleri.</summary>
    public DbSet<Registration> Registrations => Set<Registration>();

    /// <summary>EF Core modeli oluştururken veritabanı kısıtlarını ve ilişki davranışlarını tanımlar.</summary>
    /// <param name="modelBuilder">Entity yapılandırmalarını modele kaydeden EF Core aracı.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var accounts = modelBuilder.Entity<Account>();
        // Eşzamanlı hesap oluşturma isteklerinde de aynı e-posta ikinci kez kaydedilemez.
        accounts.HasIndex(account => account.Email).IsUnique();
        accounts.ToTable(table =>
            table.HasCheckConstraint("CK_Role", "[Role] IN ('Admin','User')"));

        // İstek doğrulamasına ek olarak SQL Server da tarih ve kapasite kuralını uygular.
        modelBuilder.Entity<Event>().ToTable(table =>
            table.HasCheckConstraint("CK_Event", "[Capacity] > 0 AND [EndDate] > [StartDate]"));

        var registrations = modelBuilder.Entity<Registration>();
        // İki sütun birlikte benzersizdir. Kullanıcı farklı etkinliklere ayrı ayrı kaydolabilir.
        registrations.HasIndex(registration => new { registration.EventId, registration.AccountId })
            .IsUnique();
        // Bağlı katılımcı kayıtları varken hesabın silinmesini veritabanı engeller.
        registrations.HasOne(registration => registration.Account)
            .WithMany()
            .HasForeignKey(registration => registration.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
