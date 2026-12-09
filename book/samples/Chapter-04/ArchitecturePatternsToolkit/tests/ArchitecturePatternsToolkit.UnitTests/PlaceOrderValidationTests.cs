// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.UnitTests/PlaceOrderValidationTests.cs
using ArchitecturePatternsToolkit.Application.Exceptions;
using ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;
using ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;
using ArchitecturePatternsToolkit.Application.Interfaces;
using ArchitecturePatternsToolkit.Domain.Interfaces;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace ArchitecturePatternsToolkit.UnitTests;

[TestClass]
public class PlaceOrderValidationTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithNullRequest_ThrowsValidationException()
    {
        var useCase = CreateUseCase();

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(null!));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyCustomer_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(
            Guid.Empty,
            [new OrderItemRequest(Guid.NewGuid(), 1, 10m)]);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyItems_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(Guid.NewGuid(), []);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyProductId_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(
            Guid.NewGuid(),
            [new OrderItemRequest(Guid.Empty, 1, 10m)]);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithNonPositiveQuantity_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(
            Guid.NewGuid(),
            [new OrderItemRequest(Guid.NewGuid(), 0, 10m)]);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithNegativeUnitPrice_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(
            Guid.NewGuid(),
            [new OrderItemRequest(Guid.NewGuid(), 1, -1m)]);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyCurrency_ThrowsValidationException()
    {
        var useCase = CreateUseCase();
        var request = new PlaceOrderRequest(
            Guid.NewGuid(),
            [new OrderItemRequest(Guid.NewGuid(), 1, 10m, " ")]);

        await Assert.ThrowsExceptionAsync<ValidationException>(
            () => useCase.ExecuteAsync(request));
    }

    [TestMethod]
    public async Task ExecuteAsync_WhenReservationFails_ReleasesEarlierReservations()
    {
        var repository = new Mock<IOrderRepository>();
        var inventory = new Mock<IInventoryService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var publisher = new Mock<IEventPublisher>();
        var firstProduct = Guid.NewGuid();
        var secondProduct = Guid.NewGuid();

        inventory
            .Setup(s => s.IsInStockAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        inventory
            .Setup(s => s.ReserveAsync(firstProduct, 1, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        inventory
            .Setup(s => s.ReserveAsync(secondProduct, 1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("reservation failed"));

        var useCase = new PlaceOrderUseCase(
            repository.Object,
            inventory.Object,
            unitOfWork.Object,
            publisher.Object);
        var request = new PlaceOrderRequest(
            Guid.NewGuid(),
            [
                new OrderItemRequest(firstProduct, 1, 10m),
                new OrderItemRequest(secondProduct, 1, 10m)
            ]);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => useCase.ExecuteAsync(request));

        inventory.Verify(
            s => s.ReleaseAsync(firstProduct, 1, It.IsAny<CancellationToken>()),
            Times.Once);
        repository.Verify(
            r => r.AddAsync(It.IsAny<Domain.Entities.Order>(), It.IsAny<CancellationToken>()),
            Times.Never);
        unitOfWork.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static PlaceOrderUseCase CreateUseCase()
    {
        return new PlaceOrderUseCase(
            new Mock<IOrderRepository>().Object,
            new Mock<IInventoryService>().Object,
            new Mock<IUnitOfWork>().Object,
            new Mock<IEventPublisher>().Object);
    }
}
