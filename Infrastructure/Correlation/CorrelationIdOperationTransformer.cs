using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace Payvelion.Infrastructure.Correlation;

/// <summary>
/// Documenta o header opcional X-Correlation-ID em todas as operações do documento OpenAPI,
/// permitindo informá-lo manualmente no Swagger UI.
/// </summary>
public sealed class CorrelationIdOperationTransformer : IOpenApiOperationTransformer
{
    public const string Description =
        "Identificador de correlação da requisição. Caso não informado, será gerado automaticamente.";

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        operation.Parameters ??= [];

        // Não duplica o header caso a operação já o documente (nomes de header não diferenciam maiúsculas).
        var alreadyDocumented = operation.Parameters.Any(parameter =>
            parameter.In == ParameterLocation.Header
            && string.Equals(parameter.Name, CorrelationIdMiddleware.HeaderName, StringComparison.OrdinalIgnoreCase));

        if (!alreadyDocumented)
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = CorrelationIdMiddleware.HeaderName,
                In = ParameterLocation.Header,
                Required = false,
                Description = Description,
                Schema = new OpenApiSchema { Type = "string", Format = "uuid" }
            });
        }

        return Task.CompletedTask;
    }
}
