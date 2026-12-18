using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.Core;

namespace Payvelion.Tests.Setup;

public sealed class SwaggerBrowserLifetimeTests
{
    private static readonly TimeSpan GracePeriod = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan WaitLongerThanGracePeriod = TimeSpan.FromMilliseconds(500);

    private readonly IHostApplicationLifetime _applicationLifetime = Substitute.For<IHostApplicationLifetime>();
    private readonly SwaggerBrowserLifetime _browserLifetime;

    public SwaggerBrowserLifetimeTests()
    {
        _browserLifetime = new SwaggerBrowserLifetime(_applicationLifetime, GracePeriod, NullLogger.Instance);
    }

    [Fact(DisplayName = "[PageClosed] Deve parar a aplicação quando a última aba do Swagger for fechada")]
    public async Task PageClosed_QuandoAUltimaAbaFecha_DevePararAAplicacao()
    {
        _browserLifetime.PageOpened();

        _browserLifetime.PageClosed();
        await Task.Delay(WaitLongerThanGracePeriod);

        Assert.Single(_applicationLifetime.ReceivedCalls(), IsStopApplicationCall);
    }

    [Fact(DisplayName = "[PageClosed] Não deve parar a aplicação quando a página do Swagger for recarregada")]
    public async Task PageClosed_QuandoAPaginaEhRecarregada_NaoDevePararAAplicacao()
    {
        _browserLifetime.PageOpened();

        // Recarregar a página (F5) fecha e abre a página logo em seguida.
        _browserLifetime.PageClosed();
        _browserLifetime.PageOpened();
        await Task.Delay(WaitLongerThanGracePeriod);

        Assert.DoesNotContain(_applicationLifetime.ReceivedCalls(), IsStopApplicationCall);
    }

    [Fact(DisplayName = "[PageClosed] Não deve parar a aplicação quando ainda houver outra aba do Swagger aberta")]
    public async Task PageClosed_QuandoAindaHaOutraAbaAberta_NaoDevePararAAplicacao()
    {
        _browserLifetime.PageOpened();
        _browserLifetime.PageOpened();

        _browserLifetime.PageClosed();
        await Task.Delay(WaitLongerThanGracePeriod);

        Assert.DoesNotContain(_applicationLifetime.ReceivedCalls(), IsStopApplicationCall);
    }

    private static bool IsStopApplicationCall(ICall call) =>
        call.GetMethodInfo().Name == nameof(IHostApplicationLifetime.StopApplication);
}
