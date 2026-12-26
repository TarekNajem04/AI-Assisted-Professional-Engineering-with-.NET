using DomainDrivenOrderSystem.Application.Abstractions;
using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Application.Orders;

public sealed class OrderService(IOrderRepository orders, ICustomerRepository customers, IDomainEventPublisher events, IClock clock) {
    private readonly IOrderRepository _orders = orders;
    private readonly ICustomerRepository _customers = customers;
    private readonly IDomainEventPublisher _events = events;
    private readonly IClock _clock = clock;
    private static readonly Money DefaultOrderLimit = new(10_000m, "USD");

    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var customer = await GetRequiredCustomerAsync(request.CustomerId, cancellationToken);
        if (!customer.IsActive)
        {
            throw new DomainRuleException($"Customer '{customer.Id}' is not active and cannot place orders.");
        }

        var order = Order.Create(OrderId.New(), customer.Id, _clock.UtcNow);
        await _orders.AddAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> AddItemAsync(Guid orderId, AddOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);

        order.AddItem(request.ProductId, request.ProductName, request.Quantity, new Money(request.UnitPrice, request.Currency), _clock.UtcNow);

        await _orders.SaveAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> PlaceOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);
        var limit = new Money(DefaultOrderLimit.Amount, order.Currency);
        order.Place(_clock.UtcNow, limit);
        await _orders.SaveAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> ShipOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);
        order.MarkShipped(_clock.UtcNow);
        await _orders.SaveAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> CompleteOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);
        order.Complete(_clock.UtcNow);
        await _orders.SaveAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> CancelOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);
        order.Cancel(_clock.UtcNow);
        await _orders.SaveAsync(order, cancellationToken);
        await PublishAsync(order, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await GetRequiredOrderAsync(orderId, cancellationToken);
        return order.ToResponse();
    }

    public async Task<IReadOnlyList<OrderResponse>> GetOrdersForCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        _ = await GetRequiredCustomerAsync(customerId, cancellationToken);
        var orders = await _orders.ListByCustomerAsync(customerId, cancellationToken);
        return [.. orders.Select(o => o.ToResponse())];
    }

    private async Task<Order> GetRequiredOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var id = OrderId.From(orderId);
        return await _orders.GetByIdAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException("Order", orderId.ToString());
    }

    private async Task<Customer> GetRequiredCustomerAsync(Guid customerId, CancellationToken cancellationToken)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainRuleException("Customer id is required.");
        }

        return await _customers.GetByIdAsync(customerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", customerId.ToString());
    }

    private Task PublishAsync(Order order, CancellationToken cancellationToken)
    {
        var events = order.DequeueDomainEvents();
        return _events.PublishAsync(events, cancellationToken);
    }
}
