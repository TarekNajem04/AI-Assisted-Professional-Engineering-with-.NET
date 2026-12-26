using DomainDrivenOrderSystem.Domain.Events;

namespace DomainDrivenOrderSystem.Application.Abstractions;

public interface IDomainEventPublisher
{
    Task PublishAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken = default);
}
