namespace Payvelion.Infrastructure.Correlation;

/// <summary>
/// Expõe, somente para leitura, o CorrelationId da requisição HTTP atual.
/// </summary>
public interface ICorrelationContext
{
    Guid CorrelationId { get; }
}
