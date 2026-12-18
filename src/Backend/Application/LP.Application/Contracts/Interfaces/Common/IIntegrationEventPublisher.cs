using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Common;

namespace LP.Application.Contracts.Interfaces.Common;

public interface IIntegrationEventPublisher
{
    /// <summary>False when messaging is switched off and staged events go nowhere.</summary>
    bool IsDurable { get; }

    Task PublishAsync<TIntegrationEvent>(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        where TIntegrationEvent : IIntegrationEvent;
}
