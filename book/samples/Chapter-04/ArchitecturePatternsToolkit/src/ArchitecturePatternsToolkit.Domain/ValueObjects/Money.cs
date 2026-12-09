// book/samples/Chapter-04/ArchitecturePatternsToolkit/src/ArchitecturePatternsToolkit.Domain/ValueObjects/Money.cs
using System.Globalization;
using ArchitecturePatternsToolkit.Domain.Exceptions;

namespace ArchitecturePatternsToolkit.Domain.ValueObjects;

/// <summary>
/// Represents a monetary value with currency. Immutable value object with equality by value.
/// </summary>
public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency is required.", nameof(currency));

        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsAsciiLetter))
            throw new ArgumentException(
                "Currency must be a three-letter ISO 4217 code.",
                nameof(currency));

        Amount = amount;
        Currency = normalized;
    }

    public static Money Zero(string currency) => new(0m, currency);

    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right, "add");

        return new Money(left.Amount + right.Amount, left.Currency);
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right, "subtract");

        if (left.Amount < right.Amount)
            throw new DomainException("Money subtraction cannot produce a negative amount.");

        return new Money(left.Amount - right.Amount, left.Currency);
    }

    public override string ToString() =>
        $"{Amount.ToString("F2", CultureInfo.InvariantCulture)} {Currency}";

    private static void EnsureSameCurrency(Money left, Money right, string operation)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Currency != right.Currency)
            throw new InvalidOperationException(
                $"Cannot {operation} currencies: {left.Currency} and {right.Currency}.");
    }
}
