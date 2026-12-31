using System.Diagnostics;
using Payvelion.Features.Home.BusinessRules;
using Payvelion.Features.Home.Service;
using Payvelion.Infrastructure.Correlation;

namespace Payvelion;

/// <summary>
/// Concentra as configurações da aplicação: injeção de dependência, pipeline HTTP e Swagger.
/// </summary>
public static class Setup
{
    private const string SwaggerRoute = "swagger";
    private const string SwaggerPageOpenedRoute = "/_dev/swagger/opened";
    private const string SwaggerPageClosedRoute = "/_dev/swagger/closed";

    /// <summary>
    /// Tempo de espera, após a última aba do Swagger ser fechada, antes de parar a API.
    /// Evita que um simples F5 (recarregar a página) derrube a aplicação.
    /// </summary>
    private static readonly TimeSpan SwaggerClosedGracePeriod = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddOpenApi(options => options.AddOperationTransformer<CorrelationIdOperationTransformer>());
        services.AddCorrelation();
        services.AddFeatures();

        return services;
    }

    /// <summary>
    /// Registra o contexto do CorrelationId. A interface resolve a mesma instância Scoped da classe concreta,
    /// que é inicializada pelo <see cref="CorrelationIdMiddleware"/>.
    /// </summary>
    public static IServiceCollection AddCorrelation(this IServiceCollection services)
    {
        services.AddScoped<CorrelationContext>();
        services.AddScoped<ICorrelationContext>(provider => provider.GetRequiredService<CorrelationContext>());

        return services;
    }

    /// <summary>
    /// Registra as dependências de cada serviço da pasta Features.
    /// </summary>
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        // Home
        services.AddScoped<IHomeBusinessRules, HomeBusinessRules>();
        services.AddScoped<IHomeService, HomeService>();

        return services;
    }

    public static WebApplication UseApplicationPipeline(this WebApplication app)
    {
        // Primeiro componente: o CorrelationId fica disponível para todos os componentes seguintes.
        app.UseMiddleware<CorrelationIdMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwaggerForDevelopment();
        }

        app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }

    private static void UseSwaggerForDevelopment(this WebApplication app)
    {
        var swaggerBrowserLifetime = new SwaggerBrowserLifetime(app.Lifetime, SwaggerClosedGracePeriod, app.Logger);

        app.MapOpenApi();

        // Endpoints internos chamados pela página do Swagger para avisar quando ela abre e fecha.
        app.MapPost(SwaggerPageOpenedRoute, () =>
        {
            swaggerBrowserLifetime.PageOpened();
            return Results.NoContent();
        }).ExcludeFromDescription();

        app.MapPost(SwaggerPageClosedRoute, () =>
        {
            swaggerBrowserLifetime.PageClosed();
            return Results.NoContent();
        }).ExcludeFromDescription();

        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = SwaggerRoute;
            options.SwaggerEndpoint("/openapi/v1.json", "Payvelion v1");
            options.HeadContent = $$"""
                <script>
                    navigator.sendBeacon('{{SwaggerPageOpenedRoute}}');
                    window.addEventListener('pagehide', function () {
                        navigator.sendBeacon('{{SwaggerPageClosedRoute}}');
                    });
                </script>
                """;
        });

        // Abre o Swagger no navegador assim que a API terminar de subir
        // (funciona pelo Visual Studio, por "dotnet run" e por "dotnet watch").
        app.Lifetime.ApplicationStarted.Register(() => OpenSwaggerInBrowser(app));
    }

    private static void OpenSwaggerInBrowser(WebApplication app)
    {
        var address = app.Urls.FirstOrDefault(url => url.StartsWith("https://"))
                      ?? app.Urls.FirstOrDefault();

        if (address is null)
        {
            return;
        }

        var swaggerUrl = $"{address.TrimEnd('/')}/{SwaggerRoute}";

        try
        {
            Process.Start(new ProcessStartInfo(swaggerUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Não foi possível abrir o navegador. Acesse manualmente: {SwaggerUrl}", swaggerUrl);
        }
    }
}

/// <summary>
/// Acompanha as abas do Swagger abertas no navegador e para a aplicação
/// quando a última delas é fechada (somente em Development).
/// </summary>
internal sealed class SwaggerBrowserLifetime(
    IHostApplicationLifetime applicationLifetime,
    TimeSpan gracePeriod,
    ILogger logger)
{
    private readonly Lock _sync = new();
    private int _openPages;
    private CancellationTokenSource? _pendingStop;

    public void PageOpened()
    {
        lock (_sync)
        {
            _openPages++;
            CancelPendingStop();
        }
    }

    public void PageClosed()
    {
        CancellationToken stopToken;

        lock (_sync)
        {
            _openPages = Math.Max(0, _openPages - 1);

            if (_openPages > 0)
            {
                return;
            }

            CancelPendingStop();
            _pendingStop = new CancellationTokenSource();
            stopToken = _pendingStop.Token;
        }

        _ = StopAfterGracePeriodAsync(stopToken);
    }

    private async Task StopAfterGracePeriodAsync(CancellationToken stopToken)
    {
        try
        {
            await Task.Delay(gracePeriod, stopToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        lock (_sync)
        {
            if (stopToken.IsCancellationRequested)
            {
                return;
            }
        }

        logger.LogInformation("Navegador do Swagger fechado. Parando a aplicação.");
        applicationLifetime.StopApplication();
    }

    private void CancelPendingStop()
    {
        _pendingStop?.Cancel();
        _pendingStop?.Dispose();
        _pendingStop = null;
    }
}
