// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Persistence/InMemoryUnitOfWork.cs
using ArchitecturePatternsToolkit.Application.Interfaces;

namespace ArchitecturePatternsToolkit.Infrastructure.Persistence;

/// <summary>
/// Commits the scoped in-memory session to the process-wide store.
/// </summary>
public sealed class InMemoryUnitOfWork(
    InMemoryOrderStore store,
    InMemoryPersistenceSession session) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var order in session.Pending)
            store.Upsert(order);

        session.Clear();
        return Task.CompletedTask;
    }
}
