using DomainDrivenOrderSystem.Domain.Exceptions;

namespace DomainDrivenOrderSystem.Domain.Model;

public sealed class OrderItem
{
    public string ProductId { get; }
    public string ProductName { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }
    public Money LineTotal => UnitPrice.Multiply(Quantity);

    public OrderItem(string productId, string productName, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            throw new DomainRuleException("Product id is required.");
        }

        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new DomainRuleException("Product name is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainRuleException("Quantity must be greater than zero.");
        }

        ArgumentNullException.ThrowIfNull(unitPrice);
        if (unitPrice.Amount <= 0)
        {
            throw new DomainRuleException("Unit price must be greater than zero.");
        }

        ProductId = productId.Trim();
        ProductName = productName.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}
