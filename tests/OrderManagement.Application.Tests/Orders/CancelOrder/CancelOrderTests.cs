using OrderManagement.Application.Common;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Orders.Commands.CancelOrder;
using OrderManagement.Application.Tests.TestSupport.Stubs;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Tests.Orders.CancelOrder;

public class CancelOrderTests
{
    [Fact]
    public async Task Handle_ShouldCancelOrder_WhenOrderIsPending()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        var repository = new OrderRepositoryStub(order);
        var productRepository = new ProductRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CancelOrderHandler(repository, productRepository, unitOfWork);
        var command = new CancelOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenOrderDoesNotExist()
    {
        // Arrange
        var repository = new OrderRepositoryStub();
        var productRepository = new ProductRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CancelOrderHandler(repository,productRepository, unitOfWork);
        var command = new CancelOrderCommand(Guid.NewGuid());

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, result.ErrorType);
        Assert.Equal("Order not found.", result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenOrderIsNotPending()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());
        order.Confirm();

        var repository = new OrderRepositoryStub(order);
        var productRepository = new ProductRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CancelOrderHandler(repository, productRepository, unitOfWork);
        var command = new CancelOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);
        Assert.Equal("Only pending orders can be cancelled.", result.Error);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldRestoreProductStock_WhenOrderIsCancelled()
    {
        // Arrange
        var product = new Product("Mechanical Keyboard", 299.90m, 10);

        product.RemoveStock(2);

        var order = new Order(Guid.NewGuid());
        order.AddItem(product.Id, 2, 299.90m);

        var orderRepository = new OrderRepositoryStub(order);
        var productRepository = new ProductRepositoryStub(product);
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CancelOrderHandler(orderRepository, productRepository, unitOfWork);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Cancelled, order.Status);

        Assert.Equal(10, product.Stock);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldNotRestoreStockAgain_WhenOrderIsAlreadyCancelled()
    {
        // Arrange
        var product = new Product("Mechanical Keyboard", 299.90m, 10);

        var order = new Order(Guid.NewGuid());

        order.AddItem(product.Id, 2, 299.90m);

        // Simulates an order that has already been cancelled.
        order.Cancel();

        var orderRepository = new OrderRepositoryStub(order);
        var productRepository = new ProductRepositoryStub(product);
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CancelOrderHandler(orderRepository, productRepository, unitOfWork);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);

        Assert.Equal("Only pending orders can be cancelled.", result.Error);

        Assert.Equal(10, product.Stock);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenConcurrencyExceptionOccurs()
    {
        // Arrange
        var product = new Product("Mechanical Keyboard", 299.90m, 10);

        // Simulates the stock reservation performed by CreateOrderHandler.
        product.RemoveStock(2);

        var order = new Order(Guid.NewGuid());
        order.AddItem(product.Id, 2, product.Price);

        var orderRepository = new OrderRepositoryStub(order);
        var productRepository = new ProductRepositoryStub(product);

        var unitOfWork = new UnitOfWorkStub(new ConcurrencyException("Concurrency conflict."));

        var handler = new CancelOrderHandler(orderRepository, productRepository, unitOfWork);

        var command = new CancelOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);

        Assert.Equal("Concurrency conflict.", result.Error);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
}