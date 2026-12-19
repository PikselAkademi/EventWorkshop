using System.Globalization;
using System.Threading.RateLimiting;
using EventWorkshop.API.Constants;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace EventWorkshop.API.Extensions;

/// <summary>API'nin genel ve işlem bazlı istek sınırlarını yapılandırır.</summary>
public static class RateLimitingExtensions
{
    /// <summary>Bir dakikalık pencereleri, istemciye göre sayaçları ve 429 yanıtını kaydeder.</summary>
    /// <param name="services">Hız sınırlama middleware'inin kaydedileceği servis koleksiyonu.</param>
    public static void AddWorkshopRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    var seconds = Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds));
                    context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                }

                var result = Results.Problem(
                    statusCode: StatusCodes.Status429TooManyRequests,
                    title: "İstek sınırı aşıldı.",
                    detail: "Yeniden denemeden önce Retry-After başlığında belirtilen süreyi bekleyin.");

                return new ValueTask(result.ExecuteAsync(context.HttpContext));
            };

            // Controller uçları genel kotayı paylaşır. Swagger, sağlık kontrolleri ve demo bu kotaya girmez.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is null
                    ? RateLimitPartition.GetNoLimiter("outside-api")
                    : PerMinute(GetCallerKey(context), permitLimit: 120));

            options.AddPolicy(RateLimitPolicies.Login,
                context => PerMinute(GetIpKey(context), permitLimit: 10));
            options.AddPolicy(RateLimitPolicies.AccountRegistration,
                context => PerMinute(GetIpKey(context), permitLimit: 5));
            options.AddPolicy(RateLimitPolicies.RegistrationChanges,
                context => PerMinute(GetCallerKey(context), permitLimit: 20));
        });
    }

    /// <summary>Aynı istemciyi bir dakikalık pencere boyunca aynı sayaçta tutar.</summary>
    private static RateLimitPartition<string> PerMinute(string key, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });

    /// <summary>Genel kotayı doğrulanmış hesap kimliğine veya anonim istemcinin IP adresine göre ayırır.</summary>
    private static string GetCallerKey(HttpContext context) =>
        context.User.Identity?.IsAuthenticated == true
            ? $"account:{context.User.AccountId()}"
            : GetIpKey(context);

    /// <summary>IP kotası için bağlantının uzak adresini kullanır.</summary>
    private static string GetIpKey(HttpContext context) =>
        $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
}
