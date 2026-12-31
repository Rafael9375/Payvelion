using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Payvelion.Infrastructure.Correlation;

namespace Payvelion.Tests.Infrastructure.Correlation;

public sealed class CorrelationIdOperationTransformerTests
{
    private readonly CorrelationIdOperationTransformer _transformer = new();

    private static OpenApiOperationTransformerContext CreateContext() => new()
    {
        DocumentName = "v1",
        Description = new ApiDescription(),
        ApplicationServices = new ServiceCollection().BuildServiceProvider()
    };

    [Fact(DisplayName = "[TransformAsync] Deve adicionar o header X-Correlation-ID opcional, do tipo string/uuid e sem valor predefinido")]
    public async Task TransformAsync_DeveAdicionarHeaderCorrelationIdOpcional()
    {
        // Arrange
        var operation = new OpenApiOperation();

        // Act
        await _transformer.TransformAsync(operation, CreateContext(), CancellationToken.None);

        // Assert
        var parameter = Assert.Single(operation.Parameters);
        Assert.Equal(CorrelationIdMiddleware.HeaderName, parameter.Name);
        Assert.Equal(ParameterLocation.Header, parameter.In);
        Assert.False(parameter.Required);
        Assert.Equal(CorrelationIdOperationTransformer.Description, parameter.Description);
        Assert.Equal("string", parameter.Schema.Type);
        Assert.Equal("uuid", parameter.Schema.Format);
        Assert.Null(parameter.Schema.Default);
        Assert.Null(parameter.Example);
    }

    [Fact(DisplayName = "[TransformAsync] Deve preservar os parâmetros já documentados quando a operação possuir outros parâmetros")]
    public async Task TransformAsync_DevePreservarParametrosExistentesQuandoOperacaoPossuirOutrosParametros()
    {
        // Arrange
        var existingParameter = new OpenApiParameter { Name = "id", In = ParameterLocation.Path, Required = true };
        var operation = new OpenApiOperation { Parameters = [existingParameter] };

        // Act
        await _transformer.TransformAsync(operation, CreateContext(), CancellationToken.None);

        // Assert
        Assert.Equal(2, operation.Parameters.Count);
        Assert.Same(existingParameter, operation.Parameters[0]);
        Assert.Equal(CorrelationIdMiddleware.HeaderName, operation.Parameters[1].Name);
    }

    [Theory(DisplayName = "[TransformAsync] Não deve duplicar o header quando a operação já o documentar")]
    [InlineData(CorrelationIdMiddleware.HeaderName)]
    [InlineData("x-correlation-id")]
    public async Task TransformAsync_NaoDeveDuplicarHeaderQuandoJaDocumentado(string documentedName)
    {
        // Arrange
        var documentedParameter = new OpenApiParameter { Name = documentedName, In = ParameterLocation.Header };
        var operation = new OpenApiOperation { Parameters = [documentedParameter] };

        // Act
        await _transformer.TransformAsync(operation, CreateContext(), CancellationToken.None);

        // Assert
        var parameter = Assert.Single(operation.Parameters);
        Assert.Same(documentedParameter, parameter);
    }

    [Fact(DisplayName = "[TransformAsync] Deve adicionar o header quando existir parâmetro com o mesmo nome fora do header")]
    public async Task TransformAsync_DeveAdicionarHeaderQuandoMesmoNomeEstiverForaDoHeader()
    {
        // Arrange
        var queryParameter = new OpenApiParameter { Name = CorrelationIdMiddleware.HeaderName, In = ParameterLocation.Query };
        var operation = new OpenApiOperation { Parameters = [queryParameter] };

        // Act
        await _transformer.TransformAsync(operation, CreateContext(), CancellationToken.None);

        // Assert
        Assert.Equal(2, operation.Parameters.Count);
        Assert.Single(operation.Parameters, parameter => parameter.In == ParameterLocation.Header);
    }
}
