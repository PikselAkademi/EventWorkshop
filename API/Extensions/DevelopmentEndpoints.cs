using EventWorkshop.API.Constants;
using EventWorkshop.ServiceDefaults;

namespace EventWorkshop.API.Extensions;

/// <summary>Workshop sırasında kullanılan Swagger kısayolunu ve telemetri demo uçlarını tanımlar.</summary>
public static class DevelopmentEndpoints
{
    /// <summary>Kök adresi Swagger'a yönlendirir ve yöneticiye açık gecikme demosunu ekler.</summary>
    /// <param name="app">Geliştirme ortamında bu uçların ekleneceği uygulama.</param>
    public static void MapDevelopmentEndpoints(this WebApplication app)
    {
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

        // Kontrol edilebilir bir gecikme, dağıtık izde özel bir aktivitenin nasıl göründüğünü gösterir.
        app.MapGet("/demo/slow", async (CancellationToken cancellationToken) =>
        {
            using var span = Signals.Source.StartActivity("demo.gecikme");
            await Task.Delay(2000, cancellationToken);
            return Results.Ok(new { delayMs = 2000 });
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}
