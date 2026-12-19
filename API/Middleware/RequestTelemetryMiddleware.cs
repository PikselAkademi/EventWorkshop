using System.Diagnostics;
using EventWorkshop.ServiceDefaults;

namespace EventWorkshop.API.Middleware;

/// <summary>API ve demo isteklerinin yanıt süresini, durum kodunu ve iz kimliğini kaydeder.</summary>
/// <param name="next">Zincirde isteği işleyecek sonraki adım.</param>
/// <param name="logger">İstek özetinin yazılacağı uygulama günlüğü.</param>
public class RequestTelemetryMiddleware(RequestDelegate next, ILogger logger)
{
    /// <summary>İsteği sonraki adıma iletir ve workshop kapsamındaysa işlem sonucu için telemetri üretir.</summary>
    /// <param name="context">İstek, yanıt ve seçilen endpoint bilgilerini taşıyan HTTP bağlamı.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        // Workshop metriklerine API ve demo çağrılarını dahil et. Swagger ve sağlık kontrollerini atla.
        if (!context.Request.Path.StartsWithSegments("/api") &&
            !context.Request.Path.StartsWithSegments("/demo"))
        {
            await next(context);
            return;
        }

        var startedAt = Stopwatch.GetTimestamp();
        await next(context);

        // İstek işlendikten sonra HTTP durumunu ve geçen süreyi kaydet.
        var status = context.Response.StatusCode;
        // Route şablonunu kullanmak, farklı kayıt kimliklerini günlükte aynı route altında gösterir.
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unknown";
        var duration = Stopwatch.GetElapsedTime(startedAt);

        Signals.Requests.Add(1, new KeyValuePair<string, object?>("status", status.ToString()));
        Signals.Duration.Record(duration.TotalSeconds);

        // TraceId ile günlük satırı, dağıtık izdeki istekle eşleştirilebilir.
        logger.LogInformation("{Method} {Route} HTTP {Status} TraceId={TraceId}",
            context.Request.Method, route, status, Activity.Current?.TraceId.ToString());
    }
}
