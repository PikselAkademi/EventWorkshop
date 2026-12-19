using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace EventWorkshop.Tests;

/// <summary>Hız sınırlarının gerçek API isteklerini nasıl etkilediğini test eder.</summary>
public class RateLimitTests
{
    /// <summary>Giriş ve hesap açma sınırlarının diğer istemcilerin kotasını tüketmediğini doğrular.</summary>
    [Theory]
    [InlineData("/api/auth/login", 10)]
    [InlineData("/api/auth/register", 5)]
    public async Task AccountEndpointsReturn429AfterLimit(string path, int permitLimit)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        // Geçersiz gövde, action veritabanına ulaşmadan 400 döner ancak kotadan bir istek harcar.
        for (var request = 0; request < permitLimit; request++)
        {
            using var allowed = await client.PostAsJsonAsync(path, new { });
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }

        using var blocked = await client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        var retryAfter = Assert.IsType<TimeSpan>(blocked.Headers.RetryAfter?.Delta);
        Assert.InRange(retryAfter.TotalSeconds, 1, 60);
        Assert.Equal("application/problem+json", blocked.Content.Headers.ContentType?.MediaType);
        var problem = await blocked.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(429, problem.GetProperty("status").GetInt32());

        // Test sunucusunda farklı bir uzak IP vererek aynı politikanın bağımsız sayacını kullan.
        using var body = new MemoryStream("{}"u8.ToArray());
        var otherIp = await factory.Server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress = IPAddress.Loopback;
            context.Request.Scheme = "https";
            context.Request.Method = HttpMethods.Post;
            context.Request.Path = path;
            context.Request.ContentType = "application/json";
            context.Request.ContentLength = body.Length;
            context.Request.Body = body;
        });
        Assert.Equal(StatusCodes.Status400BadRequest, otherIp.Response.StatusCode);
    }

    /// <summary>Katılım ve iptal uçlarının ortak hız sınırını tükettiğini doğrular.</summary>
    [Fact]
    public async Task RegistrationChangesShareLimit()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        for (var request = 0; request < 10; request++)
        {
            using var create = await client.PostAsync("/api/events/1/registrations", null);
            using var cancel = await client.DeleteAsync("/api/registrations/1");
            Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, cancel.StatusCode);
        }

        // İki uçtan gelen toplam 20 isteğin ardından bir sonraki katılım isteği 429 alır.
        using var blocked = await client.PostAsync("/api/events/1/registrations", null);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    /// <summary>Genel API kotasının korumalı controller uçlarını sınırlandırdığını doğrular.</summary>
    [Fact]
    public async Task GeneralLimitLeavesHealthEndpointAvailable()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        for (var request = 0; request < 120; request++)
        {
            using var allowed = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using var blocked = await client.GetAsync("/api/auth/me");
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    /// <summary>Kotaları birbirinden ayırmak için her testte yeni bir API süreci yerine bağımsız test sunucusu kurar.</summary>
    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development")
            .UseSetting("Demo:Initialize", "false")
            .UseSetting("Jwt:Key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
}
