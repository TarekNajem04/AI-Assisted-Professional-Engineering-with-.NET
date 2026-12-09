// book/samples/Chapter-04/ArchitecturePatternsToolkit/tests/ArchitecturePatternsToolkit.UnitTests/PlaceOrderUseCaseTests.cs
using ArchitecturePatternsToolkit.Application.Exceptions;
using ArchitecturePatternsToolkit.Application.Features.Orders.Contracts;
using ArchitecturePatternsToolkit.Application.Features.Orders.PlaceOrder;
using ArchitecturePatternsToolkit.Application.Interfaces;
using ArchitecturePatternsToolkit.Domain.Interfaces;
using Jeninnet.Assertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace ArchitecturePatternsToolkit.UnitTests;

/// <summary>
/// Unit tests for PlaceOrderUseCase. Proves that Clean Architecture
/// makes the use case fully testable with mocked dependencies.
/// </summary>
[TestClass]
public class PlaceOrderUseCaseTests
{
    private readonly Mock<IOrderRepository> _orderRepository = new();
    private readonly Mock<IInventoryService> _inventoryService = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IEventPublisher> _eventPublisher = new();
    private readonly PlaceOrderUseCase _useCase;

    public PlaceOrderUseCaseTests()
    {
        _useCase = new PlaceOrderUseCase(
            _orderRepository.Object,
            _inventoryService.Object,
            _unitOfWork.Object,
            _eventPublisher.Object);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithValidRequest_ReturnsOrderId()
    {
        // Arrange
        var request = new PlaceOrderRequest(
            CustomerId: Guid.NewGuid(),
            Items:
            [
                new OrderItemRequest(Guid.NewGuid(), 2, 25.00m)
            ]);

        _inventoryService
            .Setup(s => s.IsInStockAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var orderId = await _useCase.ExecuteAsync(request);

        // Assert
        orderId.Should().NotBe(Guid.Empty);
        _orderRepository.Verify(r => r.AddAsync(It.IsAny<Domain.Entities.Order>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventPublisher.Verify(e => e.PublishAsync(It.IsAny<object>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task ExecuteAsync_WhenOutOfStock_ThrowsStockUnavailableException()
    {
        // Arrange
        var request = new PlaceOrderRequest(
            CustomerId: Guid.NewGuid(),
            Items:
            [
                new OrderItemRequest(Guid.NewGuid(), 100, 10.00m)
            ]);

        _inventoryService
            .Setup(s => s.IsInStockAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act & Assert
        await FluentActions.Awaiting(() => _useCase.ExecuteAsync(request)).Should().ThrowAsync<StockUnavailableException>();
    }

    [TestMethod]
    public async Task ExecuteAsync_ReservesInventoryForEachItem()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var request = new PlaceOrderRequest(
            CustomerId: Guid.NewGuid(),
            Items:
            [
                new OrderItemRequest(productId, 3, 15.00m)
            ]);

        _inventoryService
            .Setup(s => s.IsInStockAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        await _useCase.ExecuteAsync(request);

        // Assert
        _inventoryService.Verify(
            s => s.ReserveAsync(productId, 3, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
