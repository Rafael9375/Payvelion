namespace Payvelion.Infrastructure.Correlation;

/// <summary>
/// Armazena o CorrelationId de uma requisição. Registrado como Scoped: uma instância por requisição HTTP.
/// É inicializado uma única vez pelo <see cref="CorrelationIdMiddleware"/>; os consumidores leem por <see cref="ICorrelationContext"/>.
/// </summary>
public sealed class CorrelationContext : ICorrelationContext
{
    private Guid _correlationId;

    public Guid CorrelationId => _correlationId != Guid.Empty
        ? _correlationId
        : throw new InvalidOperationException("O CorrelationId ainda não foi inicializado para esta requisição.");

    public void Initialize(Guid correlationId)
    {
        if (correlationId == Guid.Empty)
        {
            throw new ArgumentException("O CorrelationId não pode ser Guid.Empty.", nameof(correlationId));
        }

        if (_correlationId != Guid.Empty)
        {
            throw new InvalidOperationException("O CorrelationId já foi inicializado e não pode ser alterado.");
        }

        _correlationId = correlationId;
    }
}
