using OrderManagement.Application.Common;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Orders.Commands.CompleteOrder;
using OrderManagement.Application.Tests.TestSupport.Stubs;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Tests.Orders.CompleteOrder;

public class CompleteOrderTests
{
    [Fact]
    public async Task Handle_ShouldCompleteOrder_WhenOrderIsConfirmed()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());
        order.Confirm();

        var repository = new OrderRepositoryStub(order);
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CompleteOrderHandler(repository, unitOfWork);
        var command = new CompleteOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenOrderDoesNotExist()
    {
        // Arrange
        var repository = new OrderRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CompleteOrderHandler(repository, unitOfWork);
        var command = new CompleteOrderCommand(Guid.NewGuid());

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.NotFound, result.ErrorType);
        Assert.Equal("Order not found.", result.Error);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenOrderIsNotConfirmed()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        var repository = new OrderRepositoryStub(order);
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CompleteOrderHandler(repository, unitOfWork);
        var command = new CompleteOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);
        Assert.Equal("Only confirmed orders can be completed.", result.Error);

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenConcurrencyExceptionOccurs()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());
        order.Confirm();

        var repository = new OrderRepositoryStub(order);

        var unitOfWork = new UnitOfWorkStub(new ConcurrencyException("Concurrency conflict."));

        var handler = new CompleteOrderHandler(repository, unitOfWork);

        var command = new CompleteOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);

        Assert.Equal("Concurrency conflict.", result.Error);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
}