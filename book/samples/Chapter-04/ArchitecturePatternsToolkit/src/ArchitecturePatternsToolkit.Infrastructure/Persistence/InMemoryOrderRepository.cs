// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/InMemoryOrderRepository.cs
using ArchitecturePatternsToolkit.Domain.Entities;
using ArchitecturePatternsToolkit.Domain.Interfaces;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// Deterministic in-memory adapter for <see cref="IOrderRepository"/>.
/// It reads committed orders from the shared store and staged orders from
/// the current unit-of-work session.
/// </summary>
public sealed class InMemoryOrderRepository(
    InMemoryOrderStore store,
    InMemoryPersistenceSession session) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var pending = session.Pending.FirstOrDefault(order => order.Id == id);
        if (pending is not null)
            return Task.FromResult<Order?>(pending);

        store.TryGet(id, out var order);
        return Task.FromResult(order);
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        session.Track(order);
        return Task.CompletedTask;
    }
}
