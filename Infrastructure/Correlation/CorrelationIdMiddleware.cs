using Microsoft.Extensions.Primitives;

namespace Payvelion.Infrastructure.Correlation;

/// <summary>
/// Define o CorrelationId da requisição: reutiliza o header X-Correlation-ID quando ele contém
/// um único GUID válido ou gera um novo. Depois inicializa o <see cref="CorrelationContext"/>,
/// devolve o identificador no header da resposta e o adiciona ao escopo de logging.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string LogPropertyName = "CorrelationId";

    // Template do escopo de logging: expõe CorrelationId como propriedade estruturada.
    private const string LogScopeTemplate = LogPropertyName + ": {" + LogPropertyName + "}";

    // A dependência Scoped é recebida no InvokeAsync, pois o middleware convencional é criado uma única vez.
    public async Task InvokeAsync(HttpContext context, CorrelationContext correlationContext)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName]);

        correlationContext.Initialize(correlationId);

        // Aplicado no início da resposta: mantém o header mesmo quando um tratador de exceções limpa a resposta.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId.ToString();
            return Task.CompletedTask;
        });

        using (logger.BeginScope(LogScopeTemplate, correlationId))
        {
            await next(context);
        }
    }

    internal static Guid ResolveCorrelationId(StringValues headerValues) =>
        headerValues.Count == 1
        && Guid.TryParse(headerValues[0], out var received)
        && received != Guid.Empty
            ? received
            : Guid.NewGuid();
}
