// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/InMemoryPersistenceSession.cs
using ArchitecturePatternsToolkit.Domain.Entities;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// Scoped unit-of-work state. Orders are staged here and committed by
/// <see cref="InMemoryUnitOfWork"/> at the end of the request.
/// </summary>
public sealed class InMemoryPersistenceSession
{
    private readonly List<Order> _pending = [];

    public IReadOnlyList<Order> Pending => _pending;

    public void Track(Order order) => _pending.Add(order);

    public void Clear() => _pending.Clear();
}
