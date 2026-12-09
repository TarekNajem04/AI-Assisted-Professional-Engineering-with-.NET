// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Domain/Entities/Order.cs
using ArchitecturePatternsToolkit.Domain.Exceptions;
using ArchitecturePatternsToolkit.Domain.ValueObjects;

namespace ArchitecturePatternsToolkit.Domain.Entities;

/// <summary>
/// Rich domain entity representing a customer order. Contains business rules
/// and state transitions. No infrastructure dependencies.
/// </summary>
public sealed class Order
{
    private const string DefaultCurrency = "USD";
    private readonly List<OrderItem> _items = [];

    public Guid Id { get; private init; }
    public Guid CustomerId { get; private init; }
    public DateTime CreatedAt { get; private init; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public Money TotalAmount => _items.Count == 0
        ? Money.Zero(DefaultCurrency)
        : _items.Aggregate(
            Money.Zero(_items[0].UnitPrice.Currency),
            (sum, item) => sum + item.LineTotal);

    private Order() { }

    public static Order Create(Guid customerId)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("Customer ID is required.");

        return new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.Draft
        };
    }

    public void AddItem(Guid productId, int quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Can only add items to a draft order.");
        if (productId == Guid.Empty)
            throw new DomainException("Product ID is required.");
        if (quantity <= 0)
            throw new DomainException("Quantity must be positive.");
        ArgumentNullException.ThrowIfNull(unitPrice);

        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is not null)
        {
            if (existing.UnitPrice != unitPrice)
                throw new DomainException(
                    "Duplicate order items must use the same unit price and currency.");

            _items.Remove(existing);
            _items.Add(existing with { Quantity = existing.Quantity + quantity });
            return;
        }

        if (_items.Count > 0 && _items[0].UnitPrice.Currency != unitPrice.Currency)
            throw new DomainException("All order items must use the same currency.");

        _items.Add(new OrderItem(productId, quantity, unitPrice));
    }

    public void Submit()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Only draft orders can be submitted.");
        if (_items.Count == 0)
            throw new DomainException("Cannot submit an empty order.");

        Status = OrderStatus.Submitted;
    }

    public void Complete()
    {
        if (Status != OrderStatus.Submitted)
            throw new DomainException("Only submitted orders can be completed.");

        Status = OrderStatus.Completed;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Completed or OrderStatus.Cancelled)
            throw new DomainException("Completed or cancelled orders cannot be cancelled.");

        Status = OrderStatus.Cancelled;
    }
}

public record OrderItem(Guid ProductId, int Quantity, Money UnitPrice)
{
    // EF Core materializes owned collections through a parameterless constructor;
    // the domain still exposes only the meaningful constructor to callers.
    private OrderItem() : this(Guid.Empty, 0, Money.Zero("USD")) { }

    public Money LineTotal => new(UnitPrice.Amount * Quantity, UnitPrice.Currency);
}

public enum OrderStatus
{
    Draft,
    Submitted,
    Completed,
    Cancelled
}
