using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace EventWorkshop.ServiceDefaults;

/// <summary>API'nin OpenTelemetry'ye gönderdiği özel iz ve metrikleri tanımlar.</summary>
public static class Signals
{
    /// <summary>İz kaynağını ve metrik ölçerini OpenTelemetry yapılandırmasında eşleştiren ortak ad.</summary>
    public const string Name = "EventWorkshop";

    /// <summary>Giriş, katılımcı kaydı ve gecikme demosu için özel iz adımları başlatır.</summary>
    public static readonly ActivitySource Source = new(Name);
    private static readonly Meter Meter = new(Name);

    /// <summary>Başarılı ve başarısız giriş denemelerini <c>result</c> etiketiyle sayar.</summary>
    public static readonly Counter<long> Logins = Meter.CreateCounter<long>("workshop_logins");

    /// <summary>Tamamlanan kayıtları ve iş kuralı nedeniyle reddedilen denemeleri sayar.</summary>
    public static readonly Counter<long> Registrations = Meter.CreateCounter<long>("workshop_registrations");

    /// <summary>İşlenen API ve demo isteklerini HTTP durum koduna göre sayar.</summary>
    public static readonly Counter<long> Requests = Meter.CreateCounter<long>("workshop_requests");

    /// <summary>İstek sürelerinin dağılımını saniye cinsinden ölçer.</summary>
    public static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("workshop_duration_seconds");
}
