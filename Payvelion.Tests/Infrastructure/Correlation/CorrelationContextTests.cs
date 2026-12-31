using Payvelion.Infrastructure.Correlation;

namespace Payvelion.Tests.Infrastructure.Correlation;

public sealed class CorrelationContextTests
{
    [Fact(DisplayName = "[Initialize] Deve disponibilizar o CorrelationId informado")]
    public void Initialize_DeveDisponibilizarOCorrelationIdInformado()
    {
        // Arrange
        var context = new CorrelationContext();
        var correlationId = Guid.NewGuid();

        // Act
        context.Initialize(correlationId);

        // Assert
        Assert.Equal(correlationId, context.CorrelationId);
    }

    [Fact(DisplayName = "[Initialize] Não deve permitir reinicializar o contexto quando ele já foi inicializado")]
    public void Initialize_NaoDevePermitirReinicializarQuandoJaInicializado()
    {
        // Arrange
        var context = new CorrelationContext();
        var originalCorrelationId = Guid.NewGuid();
        context.Initialize(originalCorrelationId);

        // Act
        var exception = Record.Exception(() => context.Initialize(Guid.NewGuid()));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(originalCorrelationId, context.CorrelationId);
    }

    [Fact(DisplayName = "[Initialize] Deve lançar ArgumentException quando o CorrelationId for Guid.Empty")]
    public void Initialize_DeveLancarArgumentExceptionQuandoGuidEmpty()
    {
        // Arrange
        var context = new CorrelationContext();

        // Act
        var exception = Record.Exception(() => context.Initialize(Guid.Empty));

        // Assert
        Assert.IsType<ArgumentException>(exception);
    }

    [Fact(DisplayName = "[CorrelationId] Deve lançar InvalidOperationException quando o contexto não foi inicializado")]
    public void CorrelationId_DeveLancarInvalidOperationExceptionQuandoNaoInicializado()
    {
        // Arrange
        var context = new CorrelationContext();

        // Act
        var exception = Record.Exception(() => context.CorrelationId);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }
}
