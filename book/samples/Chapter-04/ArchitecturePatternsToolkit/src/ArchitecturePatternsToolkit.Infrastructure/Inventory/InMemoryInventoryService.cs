// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Infrastructure/Inventory/InMemoryInventoryService.cs
using System.Collections.Concurrent;
using ArchitecturePatternsToolkit.Domain.Interfaces;

namespace ArchitecturePatternsToolkit.Infrastructure.Inventory;

/// <summary>
/// Deterministic, thread-safe inventory adapter for the sample. Unknown
/// products start with a configurable stock level (100 by default).
/// </summary>
public sealed class InMemoryInventoryService : IInventoryService
{
    private readonly ConcurrentDictionary<Guid, int> _stock = new();
    private readonly int _defaultStock;

    public InMemoryInventoryService(int defaultStock = 100)
    {
        if (defaultStock < 0)
            throw new ArgumentOutOfRangeException(nameof(defaultStock));

        _defaultStock = defaultStock;
    }

    public Task<bool> IsInStockAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (productId == Guid.Empty || quantity <= 0)
            return Task.FromResult(false);

        return Task.FromResult(_stock.GetOrAdd(productId, _defaultStock) >= quantity);
    }

    public Task ReserveAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID is required.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        _stock.AddOrUpdate(
            productId,
            _defaultStock,
            (_, current) => current >= quantity
                ? current - quantity
                : throw new InvalidOperationException(
                    $"Product {productId} does not have {quantity} units available."));

        return Task.CompletedTask;
    }

    public Task ReleaseAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product ID is required.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        _stock.AddOrUpdate(productId, _defaultStock, (_, current) => current + quantity);
        return Task.CompletedTask;
    }
}
