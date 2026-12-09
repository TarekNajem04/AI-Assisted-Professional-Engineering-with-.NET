// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.UnitTests/MoneyTests.cs
using ArchitecturePatternsToolkit.Domain.Exceptions;
using ArchitecturePatternsToolkit.Domain.ValueObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ArchitecturePatternsToolkit.UnitTests;

[TestClass]
public class MoneyTests
{
    [TestMethod]
    public void Constructor_WithNegativeAmount_ThrowsArgumentOutOfRange()
    {
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => new Money(-1m, "USD"));
    }

    [TestMethod]
    public void Constructor_WithInvalidCurrencyCode_ThrowsArgumentException()
    {
        Assert.ThrowsException<ArgumentException>(() => new Money(1m, "US"));
        Assert.ThrowsException<ArgumentException>(() => new Money(1m, "US1"));
    }

    [TestMethod]
    public void Constructor_NormalizesCurrencyCode()
    {
        var money = new Money(1m, "usd");

        Assert.AreEqual("USD", money.Currency);
    }

    [TestMethod]
    public void Add_WithDifferentCurrencies_ThrowsInvalidOperationException()
    {
        var left = new Money(1m, "USD");
        var right = new Money(1m, "EUR");

        Assert.ThrowsException<InvalidOperationException>(() => _ = left + right);
    }

    [TestMethod]
    public void Subtract_WhenResultWouldBeNegative_ThrowsDomainException()
    {
        var left = new Money(1m, "USD");
        var right = new Money(2m, "USD");

        Assert.ThrowsException<DomainException>(() => _ = left - right);
    }

    [TestMethod]
    public void Subtract_WithSameCurrency_ReturnsDifference()
    {
        var result = new Money(5m, "USD") - new Money(2m, "USD");

        Assert.AreEqual(3m, result.Amount);
        Assert.AreEqual("USD", result.Currency);
    }

    [TestMethod]
    public void ToString_UsesInvariantFormatting()
    {
        Assert.AreEqual("1234.50 USD", new Money(1234.5m, "usd").ToString());
    }
}
