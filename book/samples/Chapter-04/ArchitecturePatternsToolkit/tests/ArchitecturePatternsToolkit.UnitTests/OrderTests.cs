// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.UnitTests/OrderTests.cs
using ArchitecturePatternsToolkit.Domain.Entities;
using ArchitecturePatternsToolkit.Domain.Exceptions;
using ArchitecturePatternsToolkit.Domain.ValueObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ArchitecturePatternsToolkit.UnitTests;

[TestClass]
public class OrderTests
{
    [TestMethod]
    public void Create_WithEmptyCustomer_ThrowsDomainException()
    {
        Assert.ThrowsException<DomainException>(() => Order.Create(Guid.Empty));
    }

    [TestMethod]
    public void AddItem_WithSameProductAndPrice_MergesQuantity()
    {
        var order = Order.Create(Guid.NewGuid());
        var productId = Guid.NewGuid();

        order.AddItem(productId, 2, new Money(10m, "USD"));
        order.AddItem(productId, 3, new Money(10m, "USD"));

        Assert.AreEqual(1, order.Items.Count);
        Assert.AreEqual(5, order.Items[0].Quantity);
        Assert.AreEqual(50m, order.TotalAmount.Amount);
        Assert.AreEqual("USD", order.TotalAmount.Currency);
    }

    [TestMethod]
    public void AddItem_WithMixedCurrency_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 1, new Money(10m, "USD"));

        Assert.ThrowsException<DomainException>(
            () => order.AddItem(Guid.NewGuid(), 1, new Money(10m, "EUR")));
    }

    [TestMethod]
    public void AddItem_WithDifferingPriceForSameProduct_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());
        var productId = Guid.NewGuid();
        order.AddItem(productId, 1, new Money(10m, "USD"));

        Assert.ThrowsException<DomainException>(
            () => order.AddItem(productId, 1, new Money(12m, "USD")));
    }

    [TestMethod]
    public void AddItem_ToSubmittedOrder_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 1, new Money(1m, "USD"));
        order.Submit();

        Assert.ThrowsException<DomainException>(
            () => order.AddItem(Guid.NewGuid(), 1, new Money(1m, "USD")));
    }

    [TestMethod]
    public void Submit_EmptyOrder_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());

        Assert.ThrowsException<DomainException>(order.Submit);
    }

    [TestMethod]
    public void Complete_DraftOrder_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());

        Assert.ThrowsException<DomainException>(order.Complete);
    }

    [TestMethod]
    public void Cancel_CompletedOrder_ThrowsDomainException()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 1, new Money(1m, "USD"));
        order.Submit();
        order.Complete();

        Assert.ThrowsException<DomainException>(order.Cancel);
    }

    [TestMethod]
    public void SubmittedOrder_CanBeCompleted()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 1, new Money(1m, "USD"));
        order.Submit();

        order.Complete();

        Assert.AreEqual(OrderStatus.Completed, order.Status);
    }

    [TestMethod]
    public void DraftOrder_CanBeCancelled()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 1, new Money(1m, "USD"));

        order.Cancel();

        Assert.AreEqual(OrderStatus.Cancelled, order.Status);
    }
}
