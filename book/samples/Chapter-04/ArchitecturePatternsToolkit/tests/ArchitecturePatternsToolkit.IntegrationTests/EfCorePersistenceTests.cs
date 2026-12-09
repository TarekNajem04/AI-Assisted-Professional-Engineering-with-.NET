// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.IntegrationTests/EfCorePersistenceTests.cs
using ArchitecturePatternsToolkit.Domain.Entities;
using ArchitecturePatternsToolkit.Domain.ValueObjects;
using ArchitecturePatternsToolkit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ArchitecturePatternsToolkit.IntegrationTests;

/// <summary>
/// Verifies that the optional EF Core model stores and reloads order lines,
/// the Money value object, and the computed total.
/// </summary>
[TestClass]
public class EfCorePersistenceTests
{
    [TestMethod]
    public async Task Order_RoundTrips_WithItemsAndTotal()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"orders-{Guid.NewGuid()}")
            .Options;

        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), 2, new Money(15.50m, "USD"));
        order.Submit();

        await using (var writeContext = new AppDbContext(options))
        {
            await writeContext.Database.EnsureCreatedAsync();
            await writeContext.Orders.AddAsync(order);
            await writeContext.SaveChangesAsync();
        }

        await using (var readContext = new AppDbContext(options))
        {
            var repository = new EfCoreOrderRepository(readContext);
            var loaded = await repository.GetByIdAsync(order.Id);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(order.Id, loaded.Id);
            Assert.AreEqual(OrderStatus.Submitted, loaded.Status);
            Assert.AreEqual(1, loaded.Items.Count);
            Assert.AreEqual(2, loaded.Items[0].Quantity);
            Assert.AreEqual(15.50m, loaded.Items[0].UnitPrice.Amount);
            Assert.AreEqual(31.00m, loaded.TotalAmount.Amount);
            Assert.AreEqual("USD", loaded.TotalAmount.Currency);
        }
    }
}
