using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Domain.Model;
using Jeninnet.Assertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DomainDrivenOrderSystem.Tests.Domain;

[TestClass]
public sealed class OrderTests
{
    [TestMethod]
    public void CreateDraftOrderEmitsCreatedEvent()
    {
        var customerId = Guid.NewGuid();
        var order = Order.Create(OrderId.New(), customerId, DateTimeOffset.UtcNow);

        order.Status.Should().Be(OrderStatus.Draft);
        order.CustomerId.Should().Be(customerId);
        order.DomainEvents.Count.Should().Be(1);
    }

    [TestMethod]
    public void AddItemWhenDraftUpdatesTotal()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        order.AddItem("SKU-1", "Keyboard", 2, new Money(100m, "USD"), DateTimeOffset.UtcNow);

        order.Items.Count.Should().Be(1);
        order.CalculateTotal().Amount.Should().Be(200m);
    }

    [TestMethod]
    public void AddItemWhenCurrencyDiffersThrowsDomainRuleException()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        order.AddItem("SKU-1", "Keyboard", 1, new Money(100m, "USD"), DateTimeOffset.UtcNow);

        Action act = () => order.AddItem("SKU-2", "Mouse", 1, new Money(50m, "EUR"), DateTimeOffset.UtcNow);

        act.Should().Throw<DomainRuleException>();
    }

    [TestMethod]
    public void PlaceEmptyOrderThrowsDomainRuleException()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        Action act = () => order.Place(DateTimeOffset.UtcNow);

        act.Should().Throw<DomainRuleException>();
    }

    [TestMethod]
    public void PlaceWhenTotalExceedsLimitThrowsDomainRuleException()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        order.AddItem("SKU-1", "Server", 2, new Money(6000m, "USD"), DateTimeOffset.UtcNow);

        Action act = () => order.Place(DateTimeOffset.UtcNow, new Money(10_000m, "USD"));

        act.Should().Throw<DomainRuleException>();
    }

    [TestMethod]
    public void LifecycleHappyPathReachesCompleted()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        order.AddItem("SKU-1", "Keyboard", 1, new Money(100m, "USD"), DateTimeOffset.UtcNow);

        order.Place(DateTimeOffset.UtcNow, new Money(10_000m, "USD"));
        order.MarkShipped(DateTimeOffset.UtcNow);
        order.Complete(DateTimeOffset.UtcNow);

        order.Status.Should().Be(OrderStatus.Completed);
        order.CompletedAt.HasValue.Should().BeTrue();
    }

    [TestMethod]
    public void CancelAfterCompletionThrowsDomainRuleException()
    {
        var order = Order.Create(OrderId.New(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        order.AddItem("SKU-1", "Keyboard", 1, new Money(100m, "USD"), DateTimeOffset.UtcNow);
        order.Place(DateTimeOffset.UtcNow);
        order.MarkShipped(DateTimeOffset.UtcNow);
        order.Complete(DateTimeOffset.UtcNow);

        Action act = () => order.Cancel(DateTimeOffset.UtcNow);

        act.Should().Throw<DomainRuleException>();
    }
}
