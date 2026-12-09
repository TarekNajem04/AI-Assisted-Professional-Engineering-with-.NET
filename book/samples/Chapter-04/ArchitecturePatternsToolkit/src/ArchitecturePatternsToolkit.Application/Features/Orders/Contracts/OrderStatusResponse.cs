// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Features/Orders/Contracts/OrderStatusResponse.cs
namespace ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;

/// <summary>
/// Output DTO for order status queries.
/// </summary>
public sealed record OrderStatusResponse(
    Guid OrderId,
    string Status,
    decimal TotalAmount,
    string Currency,
    int ItemCount,
    DateTime CreatedAt);
