using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventWorkshop.API.Models;

/// <summary>EF Core komut satırı için AppHost'u başlatmadan bir tasarım zamanı bağlamı oluşturur.</summary>
public class DesignFactory : IDesignTimeDbContextFactory<WorkshopDb>
{
    /// <summary>Migration araçları için SQL Server sağlayıcısıyla bir veritabanı bağlamı hazırlar.</summary>
    /// <remarks>Bağlantı ortam değişkeniyle verilebilir. Varsayılan hedef SQL Server LocalDB'dir.</remarks>
    /// <param name="args">EF Core aracının aktardığı komut satırı argümanları. Bağlantı seçimi bunları kullanmaz.</param>
    /// <returns>SQL Server için yapılandırılmış veritabanı bağlamı.</returns>
    public WorkshopDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<WorkshopDb>()
        .UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=EventWorkshop;Integrated Security=true;TrustServerCertificate=True").Options);
}
