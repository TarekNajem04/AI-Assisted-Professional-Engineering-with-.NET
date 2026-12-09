// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Domain/Interfaces/IInventoryService.cs
namespace ArchitecturePatternsToolkit.Domain.Interfaces;

/// <summary>
/// Inventory check abstraction. Domain defines the contract; Infrastructure implements it.
/// </summary>
public interface IInventoryService
{
    Task<bool> IsInStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task ReserveAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task ReleaseAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
}
