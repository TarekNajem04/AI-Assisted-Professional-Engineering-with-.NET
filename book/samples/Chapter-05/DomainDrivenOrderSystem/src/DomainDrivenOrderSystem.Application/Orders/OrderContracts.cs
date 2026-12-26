using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Application.Orders;

public sealed record CreateOrderRequest(Guid CustomerId);

public sealed record AddOrderItemRequest(string ProductId, string ProductName, int Quantity, decimal UnitPrice, string Currency = "USD");

public sealed record OrderItemResponse(string ProductId, string ProductName, int Quantity, decimal UnitPrice, string Currency, decimal LineTotal);

public sealed record OrderResponse(
    Guid OrderId,
    Guid CustomerId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PlacedAt,
    DateTimeOffset? ShippedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    decimal TotalAmount,
    string Currency,
    IReadOnlyList<OrderItemResponse> Items);

public static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order)
    {
        var total = order.CalculateTotal();
        return new OrderResponse(
            order.Id.Value,
            order.CustomerId,
            order.Status.ToString(),
            order.CreatedAt,
            order.PlacedAt,
            order.ShippedAt,
            order.CompletedAt,
            order.CancelledAt,
            total.Amount,
            total.Currency,
            [.. order.Items.Select(i => new OrderItemResponse(
                i.ProductId,
                i.ProductName,
                i.Quantity,
                i.UnitPrice.Amount,
                i.UnitPrice.Currency,
                i.LineTotal.Amount))]);
    }
}
