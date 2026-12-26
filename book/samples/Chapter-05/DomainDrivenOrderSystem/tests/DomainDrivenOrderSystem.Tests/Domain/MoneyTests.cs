using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Domain.Model;
using Jeninnet.Assertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DomainDrivenOrderSystem.Tests.Domain;

[TestClass]
public sealed class MoneyTests
{
    [TestMethod]
    public void AddSameCurrencyReturnsSum()
    {
        var result = new Money(10m, "USD").Add(new Money(5.50m, "USD"));

        result.Amount.Should().Be(15.50m);
        result.Currency.Should().Be("USD");
    }

    [TestMethod]
    public void AddDifferentCurrencyThrowsDomainRuleException()
    {
        Action act = () => new Money(10m, "USD").Add(new Money(5m, "EUR"));
        act.Should().Throw<DomainRuleException>();
    }

    [TestMethod]
    public void ConstructorNegativeAmountThrowsDomainRuleException()
    {
        Func<object> act = () => new Money(-1m, "USD");
        act.Should().Throw<DomainRuleException>();
    }
}
