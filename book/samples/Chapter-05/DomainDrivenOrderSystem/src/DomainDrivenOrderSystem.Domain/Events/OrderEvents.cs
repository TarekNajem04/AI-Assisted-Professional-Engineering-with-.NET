using DomainDrivenOrderSystem.Domain.Model;

namespace DomainDrivenOrderSystem.Domain.Events;

public abstract record OrderEvent(OrderId OrderId, Guid CustomerId, DateTimeOffset OccurredAt) : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
}

public sealed record OrderCreated(OrderId OrderId, Guid CustomerId, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);

public sealed record OrderItemAdded(OrderId OrderId, Guid CustomerId, string ProductId, int Quantity, Money LineTotal, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);

public sealed record OrderPlaced(OrderId OrderId, Guid CustomerId, Money TotalAmount, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);

public sealed record OrderShipped(OrderId OrderId, Guid CustomerId, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);

public sealed record OrderCompleted(OrderId OrderId, Guid CustomerId, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);

public sealed record OrderCancelled(OrderId OrderId, Guid CustomerId, DateTimeOffset OccurredAt)
    : OrderEvent(OrderId, CustomerId, OccurredAt);
