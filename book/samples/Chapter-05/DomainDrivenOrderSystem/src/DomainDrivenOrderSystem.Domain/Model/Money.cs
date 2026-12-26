using DomainDrivenOrderSystem.Domain.Exceptions;

namespace DomainDrivenOrderSystem.Domain.Model;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new DomainRuleException("Currency is required.");
        }

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3)
        {
            throw new DomainRuleException("Currency must be a 3-letter ISO code.");
        }

        if (amount < 0)
        {
            throw new DomainRuleException("Money amount cannot be negative.");
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = normalizedCurrency;
    }

    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainRuleException("Quantity must be greater than zero.");
        }

        return new Money(Amount * quantity, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new DomainRuleException($"Currency mismatch: '{Currency}' cannot be combined with '{other.Currency}'.");
        }
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
