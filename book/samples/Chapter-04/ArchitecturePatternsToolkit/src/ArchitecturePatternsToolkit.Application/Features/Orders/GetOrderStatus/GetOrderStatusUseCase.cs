// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Features/Orders/GetOrderStatus/GetOrderStatusUseCase.cs
using ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;
using ArchitecturePatternsToolkit.Domain.Interfaces;

namespace ArchitecturePatternsToolkit.Application.Features.Orders.GetOrderStatus;

/// <summary>
/// Read-only use case for querying order status. Depends only on domain interfaces.
/// </summary>
public sealed class GetOrderStatusUseCase(IOrderRepository orderRepository)
{
    public async Task<OrderStatusResponse?> ExecuteAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);

        return order is null
            ? null
            : new OrderStatusResponse(
                order.Id,
                order.Status.ToString(),
                order.TotalAmount.Amount,
                order.TotalAmount.Currency,
                order.Items.Count,
                order.CreatedAt);
    }
}
