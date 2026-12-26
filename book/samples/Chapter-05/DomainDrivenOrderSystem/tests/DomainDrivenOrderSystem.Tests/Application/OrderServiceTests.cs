using DomainDrivenOrderSystem.Application.Customers;
using DomainDrivenOrderSystem.Application.Orders;
using DomainDrivenOrderSystem.Domain.Exceptions;
using DomainDrivenOrderSystem.Infrastructure.Events;
using DomainDrivenOrderSystem.Infrastructure.Persistence;
using Jeninnet.Assertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DomainDrivenOrderSystem.Tests.Application;

[TestClass]
public sealed class OrderServiceTests
{
    [TestMethod]
    public async Task EndToEndPlaceOrderPublishesEventsAndReturnsResponse()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var customers = new InMemoryCustomerRepository();
        var orders = new InMemoryOrderRepository();
        var publisher = new InMemoryDomainEventPublisher();
        var customerService = new CustomerService(customers, clock);
        var orderService = new OrderService(orders, customers, publisher, clock);

        var customer = await customerService.CreateCustomerAsync(new CreateCustomerRequest("Ada Lovelace", "ada@example.com"));
        var order = await orderService.CreateOrderAsync(new CreateOrderRequest(customer.Id));
        order = await orderService.AddItemAsync(order.OrderId, new AddOrderItemRequest("SKU-1", "Keyboard", 2, 120m, "USD"));
        var placed = await orderService.PlaceOrderAsync(order.OrderId);

        placed.Status.Should().Be("Placed");
        placed.TotalAmount.Should().Be(240m);
        publisher.PublishedEvents.Count.Should().Be(3);
    }

    [TestMethod]
    public async Task AddItemUnknownOrderThrowsEntityNotFound()
    {
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var service = new OrderService(new InMemoryOrderRepository(), new InMemoryCustomerRepository(), new InMemoryDomainEventPublisher(), clock);

        Func<Task> act = () => service.AddItemAsync(Guid.NewGuid(), new AddOrderItemRequest("SKU-1", "Keyboard", 1, 10m, "USD"));

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    private sealed class FixedClock(DateTimeOffset now) : DomainDrivenOrderSystem.Application.Abstractions.IClock
    {
        public DateTimeOffset UtcNow { get; } = now;
    }
}
