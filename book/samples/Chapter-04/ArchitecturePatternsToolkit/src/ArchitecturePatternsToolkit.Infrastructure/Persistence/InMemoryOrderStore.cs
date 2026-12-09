// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/InMemoryOrderStore.cs
using System.Collections.Concurrent;
using ArchitecturePatternsToolkit.Domain.Entities;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// Process-wide order store used by the default in-memory persistence profile.
/// Registered as a singleton so orders survive across requests.
/// </summary>
public sealed class InMemoryOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public bool TryGet(Guid id, out Order? order) => _orders.TryGetValue(id, out order);

    public void Upsert(Order order) => _orders[order.Id] = order;
}
