using EventWorkshop.API.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace EventWorkshop.API.Filters;

/// <summary>Endpoint'lerin erişim kurallarını ve hız sınırı yanıtını iki OpenAPI belgesine de yansıtır.</summary>
public class WorkshopOperationFilter : IOperationFilter, IOpenApiOperationTransformer
{
    /// <summary>Belge bileşeninde ve işlem güvenlik gereksiniminde kullanılan ortak şema adı.</summary>
    internal const string BearerSchemeName = "Bearer";

    /// <summary>Swashbuckle belgesine erişim kurallarını ve hız sınırı yanıtını ekler.</summary>
    /// <param name="operation">Swagger'ın oluşturduğu ve filtre tarafından güncellenecek işlem.</param>
    /// <param name="context">Controller ve action üzerindeki erişim bilgilerinin bulunduğu bağlam.</param>
    public void Apply(OpenApiOperation operation, OperationFilterContext context) =>
        AddOperationMetadata(operation, context.ApiDescription.ActionDescriptor, context.Document);

    /// <summary>Yerleşik OpenAPI belgesine aynı erişim kurallarını ve hız sınırı yanıtını ekler.</summary>
    /// <param name="operation">Güncellenecek OpenAPI işlemi.</param>
    /// <param name="context">Endpoint açıklamasını ve oluşturulan belgeyi taşıyan bağlam.</param>
    /// <param name="cancellationToken">Belge üretiminin iptal belirteci.</param>
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        AddOperationMetadata(operation, context.Description.ActionDescriptor, context.Document);
        return Task.CompletedTask;
    }

    /// <summary>Endpoint bilgilerini ortak Bearer şemasına ve hata yanıtlarına dönüştürür.</summary>
    private static void AddOperationMetadata(
        OpenApiOperation operation,
        ActionDescriptor action,
        OpenApiDocument? document)
    {
        operation.Responses ??= new OpenApiResponses();
        if (action is ControllerActionDescriptor)
        {
            operation.Responses.TryAdd("429", new OpenApiResponse
            {
                Description = "İstek sınırı aşıldı. Retry-After başlığı bekleme süresini saniye cinsinden bildirir."
            });
        }

        var metadata = action.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any())
            return;

        var authorization = metadata.OfType<IAuthorizeData>().ToList();
        if (authorization.Count == 0)
            return;

        // Bu referans, Swagger'da tanımlanan Bearer şemasını ilgili isteğe bağlar.
        var bearerScheme = new OpenApiSecuritySchemeReference(BearerSchemeName, document);
        operation.Security = [new OpenApiSecurityRequirement { [bearerScheme] = [] }];

        var requiresAdmin = authorization.Any(requirement => requirement.Roles == Roles.Admin);
        operation.Description += requiresAdmin ? " Admin rolü gerekir." : " Oturum gerekir.";
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Token eksik veya geçersiz" });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Yetki yetersiz" });
    }
}
