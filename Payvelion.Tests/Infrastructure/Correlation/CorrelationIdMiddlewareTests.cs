using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Payvelion.Infrastructure.Correlation;

namespace Payvelion.Tests.Infrastructure.Correlation;

public sealed class CorrelationIdMiddlewareTests
{
    private static readonly RequestDelegate EmptyNext = _ => Task.CompletedTask;

    private static CorrelationIdMiddleware CreateMiddleware(RequestDelegate next) =>
        new(next, NullLogger<CorrelationIdMiddleware>.Instance);

    [Fact(DisplayName = "[InvokeAsync] Deve gerar um novo CorrelationId quando o header estiver ausente")]
    public async Task InvokeAsync_DeveGerarNovoCorrelationIdQuandoHeaderAusente()
    {
        // Arrange
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        var correlationContext = new CorrelationContext();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.NotEqual(Guid.Empty, correlationContext.CorrelationId);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve reutilizar o CorrelationId quando o header contiver um GUID válido")]
    public async Task InvokeAsync_DeveReutilizarCorrelationIdQuandoHeaderValido()
    {
        // Arrange
        var receivedCorrelationId = Guid.NewGuid();
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = receivedCorrelationId.ToString();
        var correlationContext = new CorrelationContext();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.Equal(receivedCorrelationId, correlationContext.CorrelationId);
    }

    [Theory(DisplayName = "[InvokeAsync] Deve gerar um novo CorrelationId quando o header for inválido ou vazio")]
    [InlineData("valor-invalido")]
    [InlineData("12345")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task InvokeAsync_DeveGerarNovoCorrelationIdQuandoHeaderInvalido(string headerValue)
    {
        // Arrange
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = headerValue;
        var correlationContext = new CorrelationContext();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.NotEqual(Guid.Empty, correlationContext.CorrelationId);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve gerar um novo CorrelationId quando o header contiver Guid.Empty")]
    public async Task InvokeAsync_DeveGerarNovoCorrelationIdQuandoHeaderGuidEmpty()
    {
        // Arrange
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = Guid.Empty.ToString();
        var correlationContext = new CorrelationContext();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.NotEqual(Guid.Empty, correlationContext.CorrelationId);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve gerar um novo CorrelationId quando o header possuir múltiplos valores")]
    public async Task InvokeAsync_DeveGerarNovoCorrelationIdQuandoHeaderPossuirMultiplosValores()
    {
        // Arrange
        var firstCorrelationId = Guid.NewGuid();
        var secondCorrelationId = Guid.NewGuid();
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] =
            new StringValues([firstCorrelationId.ToString(), secondCorrelationId.ToString()]);
        var correlationContext = new CorrelationContext();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.NotEqual(Guid.Empty, correlationContext.CorrelationId);
        Assert.DoesNotContain(correlationContext.CorrelationId, new[] { firstCorrelationId, secondCorrelationId });
    }

    [Fact(DisplayName = "[InvokeAsync] Deve retornar o CorrelationId no header da resposta")]
    public async Task InvokeAsync_DeveRetornarCorrelationIdNoHeaderDaResposta()
    {
        // Arrange
        var receivedCorrelationId = Guid.NewGuid();
        var (httpContext, response) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = receivedCorrelationId.ToString();

        // Act
        await CreateMiddleware(EmptyNext).InvokeAsync(httpContext, new CorrelationContext());
        await response.StartAsync();

        // Assert
        var responseHeader = Assert.Single(httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName]);
        Assert.Equal(receivedCorrelationId.ToString(), responseHeader);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve executar o próximo componente do pipeline uma única vez com o mesmo HttpContext")]
    public async Task InvokeAsync_DeveExecutarProximoComponenteUmaVez()
    {
        // Arrange
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        var receivedContexts = new List<HttpContext>();
        RequestDelegate next = context =>
        {
            receivedContexts.Add(context);
            return Task.CompletedTask;
        };

        // Act
        await CreateMiddleware(next).InvokeAsync(httpContext, new CorrelationContext());

        // Assert
        var receivedContext = Assert.Single(receivedContexts);
        Assert.Same(httpContext, receivedContext);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve inicializar o CorrelationContext antes de executar o próximo componente")]
    public async Task InvokeAsync_DeveInicializarContextoAntesDoProximoComponente()
    {
        // Arrange
        var receivedCorrelationId = Guid.NewGuid();
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = receivedCorrelationId.ToString();
        var correlationContext = new CorrelationContext();
        Guid? correlationIdInNext = null;
        RequestDelegate next = _ =>
        {
            correlationIdInNext = correlationContext.CorrelationId;
            return Task.CompletedTask;
        };

        // Act
        await CreateMiddleware(next).InvokeAsync(httpContext, correlationContext);

        // Assert
        Assert.Equal(receivedCorrelationId, correlationIdInNext);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve manter o CorrelationId no contexto e na resposta quando o próximo componente lançar exceção")]
    public async Task InvokeAsync_DeveManterCorrelationIdQuandoProximoComponenteLancarExcecao()
    {
        // Arrange
        var receivedCorrelationId = Guid.NewGuid();
        var (httpContext, response) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = receivedCorrelationId.ToString();
        var correlationContext = new CorrelationContext();
        RequestDelegate next = _ => throw new InvalidOperationException("falha simulada");

        // Act
        var exception = await Record.ExceptionAsync(
            () => CreateMiddleware(next).InvokeAsync(httpContext, correlationContext));

        // Um tratador de exceções limpa a resposta (inclusive os headers) antes de escrever o erro.
        httpContext.Response.Headers.Clear();
        await response.StartAsync();

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(receivedCorrelationId, correlationContext.CorrelationId);
        Assert.Equal(receivedCorrelationId.ToString(), httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName]);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve incluir o CorrelationId no escopo dos logs escritos pelos próximos componentes")]
    public async Task InvokeAsync_DeveIncluirCorrelationIdNoEscopoDosLogs()
    {
        // Arrange
        var receivedCorrelationId = Guid.NewGuid();
        var loggerProvider = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider));
        var endpointLogger = loggerFactory.CreateLogger("Endpoint");
        var middleware = new CorrelationIdMiddleware(
            _ =>
            {
                endpointLogger.LogInformation("log do endpoint");
                return Task.CompletedTask;
            },
            loggerFactory.CreateLogger<CorrelationIdMiddleware>());
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();
        httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = receivedCorrelationId.ToString();

        // Act
        await middleware.InvokeAsync(httpContext, new CorrelationContext());

        // Assert
        var log = Assert.Single(loggerProvider.Logs);
        var scopeProperty = Assert.Single(
            log.ScopeProperties,
            property => property.Key == CorrelationIdMiddleware.LogPropertyName);
        Assert.Equal(receivedCorrelationId, scopeProperty.Value);
    }

    [Fact(DisplayName = "[InvokeAsync] Não deve manter o CorrelationId no escopo dos logs quando a requisição terminar")]
    public async Task InvokeAsync_NaoDeveManterCorrelationIdNoEscopoQuandoRequisicaoTerminar()
    {
        // Arrange
        var loggerProvider = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider));
        var logger = loggerFactory.CreateLogger("Endpoint");
        var middleware = new CorrelationIdMiddleware(EmptyNext, loggerFactory.CreateLogger<CorrelationIdMiddleware>());
        var (httpContext, _) = TestHttpResponseFeature.CreateHttpContext();

        // Act
        await middleware.InvokeAsync(httpContext, new CorrelationContext());
        logger.LogInformation("log após a requisição");

        // Assert
        var log = Assert.Single(loggerProvider.Logs);
        Assert.DoesNotContain(log.ScopeProperties, property => property.Key == CorrelationIdMiddleware.LogPropertyName);
    }

    [Fact(DisplayName = "[InvokeAsync] Deve isolar o CorrelationId entre requisições simultâneas")]
    public async Task InvokeAsync_DeveIsolarCorrelationIdEntreRequisicoesSimultaneas()
    {
        // Arrange
        const int requestCount = 50;
        var services = new ServiceCollection();
        services.AddCorrelation();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var loggerProvider = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider));
        var endpointLogger = loggerFactory.CreateLogger("Endpoint");

        // Todas as requisições aguardam juntas antes de ler o contexto, para forçar a concorrência.
        var allRequestsStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var startedRequests = 0;

        var middleware = new CorrelationIdMiddleware(
            async context =>
            {
                if (Interlocked.Increment(ref startedRequests) == requestCount)
                {
                    allRequestsStarted.SetResult();
                }

                await allRequestsStarted.Task;

                var correlationContext = context.RequestServices.GetRequiredService<ICorrelationContext>();
                context.Items["ObservedCorrelationId"] = correlationContext.CorrelationId;
                endpointLogger.LogInformation("{SentCorrelationId}", context.Request.Headers[CorrelationIdMiddleware.HeaderName].ToString());
            },
            loggerFactory.CreateLogger<CorrelationIdMiddleware>());

        var sentCorrelationIds = Enumerable.Range(0, requestCount).Select(_ => Guid.NewGuid()).ToList();

        // Act
        var observedCorrelationIds = await Task.WhenAll(sentCorrelationIds.Select(sentCorrelationId => Task.Run(async () =>
        {
            await using var scope = provider.CreateAsyncScope();
            var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            httpContext.Request.Headers[CorrelationIdMiddleware.HeaderName] = sentCorrelationId.ToString();

            await middleware.InvokeAsync(httpContext, scope.ServiceProvider.GetRequiredService<CorrelationContext>());

            return (Guid)httpContext.Items["ObservedCorrelationId"]!;
        })));

        // Assert
        Assert.Equal(sentCorrelationIds, observedCorrelationIds);
        Assert.Equal(requestCount, loggerProvider.Logs.Count);
        Assert.All(loggerProvider.Logs, log =>
        {
            var scopeProperty = Assert.Single(
                log.ScopeProperties,
                property => property.Key == CorrelationIdMiddleware.LogPropertyName);
            Assert.Equal(log.Message, scopeProperty.Value?.ToString());
        });
    }
}
