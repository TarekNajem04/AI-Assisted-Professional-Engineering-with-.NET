using DomainDrivenOrderSystem.Domain.Events;
using DomainDrivenOrderSystem.Domain.Exceptions;

namespace DomainDrivenOrderSystem.Domain.Model;

/// <summary>
/// Aggregate root for the order lifecycle. Enforces invariants and records domain events.
/// </summary>
public sealed class Order
{
    private readonly List<OrderItem> _items = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    public OrderId Id { get; }
    public Guid CustomerId { get; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? PlacedAt { get; private set; }
    public DateTimeOffset? ShippedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string Currency => _items.Count == 0 ? "USD" : _items[0].UnitPrice.Currency;

    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private Order(OrderId id, Guid customerId, DateTimeOffset createdAt)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainRuleException("A customer id is required to create an order.");
        }

        Id = id;
        CustomerId = customerId;
        CreatedAt = createdAt;
        Status = OrderStatus.Draft;
    }

    public static Order Create(OrderId id, Guid customerId, DateTimeOffset createdAt)
    {
        var order = new Order(id, customerId, createdAt);
        order._domainEvents.Add(new OrderCreated(id, customerId, createdAt));
        return order;
    }

    public void AddItem(string productId, string productName, int quantity, Money unitPrice, DateTimeOffset occurredAt)
    {
        EnsureDraft();
        if (_items.Count > 0 && !string.Equals(Currency, unitPrice.Currency, StringComparison.Ordinal))
        {
            throw new DomainRuleException($"All order items must use the same currency. Expected '{Currency}', got '{unitPrice.Currency}'.");
        }

        var item = new OrderItem(productId, productName, quantity, unitPrice);
        _items.Add(item);
        _domainEvents.Add(new OrderItemAdded(Id, CustomerId, item.ProductId, item.Quantity, item.LineTotal, occurredAt));
    }

    public Money CalculateTotal()
    {
        var currency = Currency;
        return _items.Aggregate(Money.Zero(currency), (current, item) => current.Add(item.LineTotal));
    }

    public void Place(DateTimeOffset occurredAt, Money? maxTotal = null)
    {
        EnsureDraft();
        if (_items.Count == 0)
        {
            throw new DomainRuleException("Cannot place an empty order.");
        }

        var total = CalculateTotal();
        if (maxTotal is not null)
        {
            if (!string.Equals(total.Currency, maxTotal.Currency, StringComparison.Ordinal))
            {
                throw new DomainRuleException($"Order currency '{total.Currency}' does not match the limit currency '{maxTotal.Currency}'.");
            }

            if (total.IsGreaterThan(maxTotal))
            {
                throw new DomainRuleException($"Order total {total} exceeds the allowed maximum {maxTotal}.");
            }
        }

        Status = OrderStatus.Placed;
        PlacedAt = occurredAt;
        _domainEvents.Add(new OrderPlaced(Id, CustomerId, total, occurredAt));
    }

    public void MarkShipped(DateTimeOffset occurredAt)
    {
        EnsureStatus(OrderStatus.Placed, "Only a placed order can be shipped.");
        Status = OrderStatus.Shipped;
        ShippedAt = occurredAt;
        _domainEvents.Add(new OrderShipped(Id, CustomerId, occurredAt));
    }

    public void Complete(DateTimeOffset occurredAt)
    {
        EnsureStatus(OrderStatus.Shipped, "Only a shipped order can be completed.");
        Status = OrderStatus.Completed;
        CompletedAt = occurredAt;
        _domainEvents.Add(new OrderCompleted(Id, CustomerId, occurredAt));
    }

    public void Cancel(DateTimeOffset occurredAt)
    {
        if (Status is OrderStatus.Completed or OrderStatus.Cancelled)
        {
            throw new DomainRuleException($"Cannot cancel an order in status '{Status}'.");
        }

        Status = OrderStatus.Cancelled;
        CancelledAt = occurredAt;
        _domainEvents.Add(new OrderCancelled(Id, CustomerId, occurredAt));
    }

    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        if (_domainEvents.Count == 0)
        {
            return [];
        }

        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    private void EnsureDraft()
    {
        if (Status != OrderStatus.Draft)
        {
            throw new DomainRuleException($"Order can only be modified while in Draft status. Current status: '{Status}'.");
        }
    }

    private void EnsureStatus(OrderStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new DomainRuleException(message);
        }
    }
}
