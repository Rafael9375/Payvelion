using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;

namespace Payvelion.Tests.Infrastructure.Correlation;

/// <summary>
/// Resposta HTTP de teste: guarda os callbacks de OnStarting para dispará-los quando o teste simular o início da resposta.
/// </summary>
internal sealed class TestHttpResponseFeature : HttpResponseFeature
{
    private readonly List<(Func<object, Task> Callback, object State)> _onStarting = [];

    public override void OnStarting(Func<object, Task> callback, object state) => _onStarting.Add((callback, state));

    public async Task StartAsync()
    {
        // O ASP.NET Core executa os callbacks na ordem inversa do registro.
        for (var index = _onStarting.Count - 1; index >= 0; index--)
        {
            await _onStarting[index].Callback(_onStarting[index].State);
        }
    }

    public static (DefaultHttpContext Context, TestHttpResponseFeature Response) CreateHttpContext()
    {
        var response = new TestHttpResponseFeature();
        var context = new DefaultHttpContext();
        context.Features.Set<IHttpResponseFeature>(response);

        return (context, response);
    }
}

internal sealed record CapturedLog(string Message, IReadOnlyList<KeyValuePair<string, object?>> ScopeProperties);

/// <summary>
/// Provedor de logging de teste: registra cada log com as propriedades dos escopos ativos no momento da escrita.
/// </summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private IExternalScopeProvider _scopeProvider = new LoggerExternalScopeProvider();

    public ConcurrentQueue<CapturedLog> Logs { get; } = new();

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);

    public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopeProvider = scopeProvider;

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => provider._scopeProvider.Push(state);

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var scopeProperties = new List<KeyValuePair<string, object?>>();

            provider._scopeProvider.ForEachScope(
                (scope, properties) =>
                {
                    if (scope is IEnumerable<KeyValuePair<string, object?>> structuredScope)
                    {
                        properties.AddRange(structuredScope);
                    }
                },
                scopeProperties);

            provider.Logs.Enqueue(new CapturedLog(formatter(state, exception), scopeProperties));
        }
    }
}
