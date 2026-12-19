using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace EventWorkshop.ServiceDefaults.Extensions;

/// <summary>Resmi Aspire ayarlarına EventWorkshop'a özgü ölçüm ve iz kaynaklarını ekler.</summary>
public static class WorkshopTelemetryExtensions
{
    /// <summary>Workshop sayaçlarını, etkinlik izlerini ve SQL istemcisi izlerini OpenTelemetry'ye bağlar.</summary>
    /// <param name="builder">Aspire servis varsayılanlarını kullanan uygulamanın oluşturucusu.</param>
    public static void AddWorkshopTelemetry(this IHostApplicationBuilder builder)
    {
        // Workshop ölçümleri Aspire'ın yapılandırdığı OpenTelemetry sağlayıcılarını kullanır.
        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics.AddMeter(Signals.Name))
            .WithTracing(tracing => tracing
                .AddSource(Signals.Name)
                .AddSqlClientInstrumentation());
    }
}
