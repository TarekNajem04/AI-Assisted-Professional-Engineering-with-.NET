using System.Collections.Concurrent;
using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Domain.Events;

namespace DomainDrivenOrderSystem.Infrastructure.Events;

public sealed class InMemoryDomainEventPublisher : IDomainEventPublisher {
    private readonly ConcurrentQueue<IDomainEvent> _published = new();

    public IReadOnlyCollection<IDomainEvent> PublishedEvents => [.. _published];

    public Task PublishAsync(IReadOnlyCollection<IDomainEvent> events, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(events);
        foreach(var domainEvent in events) {
            _published.Enqueue(domainEvent);
        }

        return Task.CompletedTask;
    }
}
