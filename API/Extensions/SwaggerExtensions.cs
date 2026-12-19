using EventWorkshop.API.Filters;
using Microsoft.OpenApi;

namespace EventWorkshop.API.Extensions;

/// <summary>EventWorkshop'un Swagger ve ASP.NET Core OpenAPI belgelerini yapılandırır.</summary>
public static class SwaggerExtensions
{
    /// <summary>API açıklamalarını, XML yorumlarını ve Bearer güvenlik şemasını Swagger belgesine ekler.</summary>
    /// <param name="services">Swagger üreticisinin kaydedileceği servis koleksiyonu.</param>
    public static void AddWorkshopSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", CreateDocumentInfo());

            // Derleyicinin oluşturduğu XML dosyasından action ve DTO açıklamalarını OpenAPI'ye al.
            var xmlPath = Path.ChangeExtension(typeof(SwaggerExtensions).Assembly.Location, ".xml");
            options.IncludeXmlComments(xmlPath);
            options.AddSecurityDefinition(WorkshopOperationFilter.BearerSchemeName, CreateBearerScheme());
            options.OperationFilter<WorkshopOperationFilter>();
        });
    }

    /// <summary>ASP.NET Core'un yerleşik OpenAPI üreticisini aynı belge bilgileri ve JWT kurallarıyla kaydeder.</summary>
    /// <param name="services">OpenAPI üreticisinin kaydedileceği servis koleksiyonu.</param>
    public static void AddWorkshopOpenApi(this IServiceCollection services)
    {
        // .NET 10, XML yorumlarını bu belgeye derleme sırasında ekler.
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = CreateDocumentInfo();
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes.Add(WorkshopOperationFilter.BearerSchemeName, CreateBearerScheme());

                return Task.CompletedTask;
            });
            options.AddOperationTransformer<WorkshopOperationFilter>();
        });
    }

    /// <summary>İki belge üreticisinin paylaştığı başlığı, sürümü ve kullanım açıklamasını oluşturur.</summary>
    private static OpenApiInfo CreateDocumentInfo() => new()
    {
        Title = "Event Workshop API",
        Version = "v1",
        Description = "Önce /api/auth/login çağrısını çalıştırın. Authorize alanına yalnızca accessToken değerini girin. Tarihler UTC veya saat dilimi içeren ISO 8601 biçimindedir."
    };

    /// <summary>Her belge için JWT erişim tokenı şemasını oluşturur.</summary>
    private static OpenApiSecurityScheme CreateBearerScheme() => new()
    {
        Scheme = "bearer",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Description = "Bearer öneki olmadan JWT girin."
    };
}
