using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

// Mevcut SQL Server bağlantısı bir Aspire kaynağı olarak tanımlanır.
var database = builder.AddConnectionString("DefaultConnection");
// Yerel geliştirmede gizli parametreler AppHost User Secrets içinden okunur.
var key = builder.AddParameter("jwt-key", secret: true);
var password = builder.AddParameter("demo-password", secret: true);

// Aspire API'yi ayrı bir süreç olarak başlatır ve yapılandırmasını ortam değişkenleriyle aktarır.
var api = builder.AddProject<Projects.EventWorkshop_API>("event-api")
    .WithReference(database)
    .WithEnvironment("OTEL_SERVICE_NAME", "event-api")
    .WithEnvironment("Jwt__Key", key)
    .WithEnvironment("Jwt__Issuer", "EventWorkshop")
    .WithEnvironment("Jwt__Audience", "EventWorkshop.API")
    .WithEnvironment("Jwt__ExpireMinutes", "30")
    .WithEnvironment("Demo__Password", password)
    .WithEnvironment("Demo__Initialize", "true")
    .WithHttpHealthCheck("/health");

if (builder.Configuration.GetValue<bool>("Grafana:Enabled"))
{
    // Grafana etkinse API'nin OTLP hedefi ve erişim başlıkları bu değişkenlerle ayarlanır.
    var endpoint = builder.AddParameter("grafana-endpoint");
    var headers = builder.AddParameter("grafana-headers", secret: true);
    api.WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint)
       .WithEnvironment("OTEL_EXPORTER_OTLP_HEADERS", headers)
       .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf")
       .WithEnvironment("OTEL_METRIC_EXPORT_INTERVAL", "5000");
}

// Dashboard'dan elle başlatılan testler, çalışan API'nin derleme dosyalarından ayrı bir dizin kullanır.
var solutionDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, ".."));
var testArtifacts = Path.Combine(builder.AppHostDirectory, "obj", "dashboard-tests");
builder.AddExecutable(
        "workshop-tests",
        "dotnet",
        solutionDirectory,
        "test", "Tests/EventWorkshop.Tests.csproj", "--nologo",
        "--artifacts-path", testArtifacts,
        "--logger", "console;verbosity=minimal")
    .WithExplicitStart();

builder.Build().Run();
