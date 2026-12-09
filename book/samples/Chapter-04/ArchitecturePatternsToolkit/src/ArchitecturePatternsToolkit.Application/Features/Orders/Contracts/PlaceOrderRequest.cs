// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Features/Orders/Contracts/PlaceOrderRequest.cs
namespace ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;

/// <summary>
/// Input DTO for placing an order. Records are immutable by default.
/// </summary>
public sealed record PlaceOrderRequest(
    Guid CustomerId,
    IReadOnlyList<OrderItemRequest> Items);

public sealed record OrderItemRequest(
    Guid ProductId,
    int Quantity,
    decimal UnitPrice,
    string Currency = "USD");
