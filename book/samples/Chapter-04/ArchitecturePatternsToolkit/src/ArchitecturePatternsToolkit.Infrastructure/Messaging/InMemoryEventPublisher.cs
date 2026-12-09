// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Messaging/InMemoryEventPublisher.cs
using System.Collections.Concurrent;
using ArchitecturePatternsToolkit.Application.Interfaces;

namespace ArchitecturePatternsToolkit.Infrastructure.Messaging;

/// <summary>
/// Thread-safe in-memory event publisher for development and testing.
/// </summary>
public sealed class InMemoryEventPublisher : IEventPublisher
{
    private readonly ConcurrentQueue<object> _events = new();

    public IReadOnlyCollection<object> Events => _events.ToArray();

    public Task PublishAsync<T>(
        T domainEvent,
        CancellationToken cancellationToken = default) where T : class
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        _events.Enqueue(domainEvent);
        return Task.CompletedTask;
    }
}
