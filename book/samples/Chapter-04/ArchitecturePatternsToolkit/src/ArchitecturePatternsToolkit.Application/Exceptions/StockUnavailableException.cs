// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Exceptions/StockUnavailableException.cs
namespace ArchitecturePatternsToolkit.Application.Exceptions;

/// <summary>
/// Raised when an order cannot be placed because inventory cannot satisfy
/// one of the requested lines. The API maps this to HTTP 409 Conflict.
/// </summary>
public sealed class StockUnavailableException(Guid productId, int requestedQuantity)
    : Exception($"Product {productId} is not in stock for quantity {requestedQuantity}.")
{
    public Guid ProductId { get; } = productId;
    public int RequestedQuantity { get; } = requestedQuantity;
}
