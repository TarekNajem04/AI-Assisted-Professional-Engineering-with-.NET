// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Application/Features/Orders/PlaceOrder/PlaceOrderUseCase.cs
using ArchitecturePatternsToolkit.Application.Exceptions;
using ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;
using ArchitecturePatternsToolkit.Application.Interfaces;
using ArchitecturePatternsToolkit.Domain.Entities;
using ArchitecturePatternsToolkit.Domain.Events;
using ArchitecturePatternsToolkit.Domain.Interfaces;
using ArchitecturePatternsToolkit.Domain.ValueObjects;

namespace ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;

/// <summary>
/// Use case for placing a new order. Depends only on domain and application
/// abstractions — no infrastructure references.
/// </summary>
public sealed class PlaceOrderUseCase(
    IOrderRepository orderRepository,
    IInventoryService inventoryService,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
{
    public async Task<Guid> ExecuteAsync(
        PlaceOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        Validate(request);

        var order = Order.Create(request.CustomerId);
        var reserved = new List<OrderItemRequest>();

        try
        {
            // Validate inventory before mutating either the aggregate or the stock.
            foreach (var item in request.Items)
            {
                var isInStock = await inventoryService.IsInStockAsync(
                    item.ProductId, item.Quantity, cancellationToken);

                if (!isInStock)
                    throw new StockUnavailableException(item.ProductId, item.Quantity);

                order.AddItem(
                    item.ProductId,
                    item.Quantity,
                    new Money(item.UnitPrice, item.Currency));
            }

            foreach (var item in request.Items)
            {
                await inventoryService.ReserveAsync(
                    item.ProductId, item.Quantity, cancellationToken);
                reserved.Add(item);
            }

            order.Submit();
            await orderRepository.AddAsync(order, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await ReleaseReservationsAsync(reserved);
            throw;
        }

        await eventPublisher.PublishAsync(
            new OrderPlacedEvent(order.Id, order.CustomerId, DateTime.UtcNow),
            cancellationToken);

        return order.Id;
    }

    private static void Validate(PlaceOrderRequest request)
    {
        if (request is null)
            throw new ValidationException("Request body is required.");
        if (request.CustomerId == Guid.Empty)
            throw new ValidationException("CustomerId is required.");
        if (request.Items is null || request.Items.Count == 0)
            throw new ValidationException("At least one order item is required.");

        foreach (var item in request.Items)
        {
            if (item is null)
                throw new ValidationException("Order items cannot be null.");
            if (item.ProductId == Guid.Empty)
                throw new ValidationException("ProductId is required.");
            if (item.Quantity <= 0)
                throw new ValidationException("Quantity must be greater than zero.");
            if (item.UnitPrice < 0)
                throw new ValidationException("UnitPrice cannot be negative.");
            if (string.IsNullOrWhiteSpace(item.Currency))
                throw new ValidationException("Currency is required.");
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Compensation must not mask the original failure.")]
    private async Task ReleaseReservationsAsync(IEnumerable<OrderItemRequest> reserved)
    {
        foreach (var item in reserved)
        {
            try
            {
                await inventoryService.ReleaseAsync(
                    item.ProductId, item.Quantity, CancellationToken.None);
            }
            catch (Exception)
            {
                // Best-effort compensation. The original failure is rethrown below.
            }
        }
    }
}
