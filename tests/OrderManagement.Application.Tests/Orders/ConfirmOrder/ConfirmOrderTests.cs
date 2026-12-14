using OrderManagement.Application.Common;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Orders.Commands.ConfirmOrder;
using OrderManagement.Application.Tests.TestSupport.Stubs;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Tests.Orders.ConfirmOrder;

public class ConfirmOrderTests
{
    [Fact]
    public async Task Handle_ShouldConfirmOrder_WhenOrderIsPending()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        var repository = new OrderRepositoryStub(order);
        var unitOfWork = new UnitOfWorkStub();

        var handler = new ConfirmOrderHandler(repository, unitOfWork);
        var command = new ConfirmOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnNotFound_WhenOrderDoesNotExist()
    {
        // Arrange
        var repository = new OrderRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new ConfirmOrderHandler(repository, unitOfWork);
        var command = new ConfirmOrderCommand(Guid.NewGuid());

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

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
        var unitOfWork = new UnitOfWorkStub();

        var handler = new ConfirmOrderHandler(repository, unitOfWork);
        var command = new ConfirmOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);
        Assert.Equal("Only pending orders can be confirmed.", result.Error);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCallCount);
    }

    [Fact]
    public async Task Handle_ShouldReturnConflict_WhenConcurrencyExceptionOccurs()
    {
        // Arrange
        var order = new Order(Guid.NewGuid());

        var repository = new OrderRepositoryStub(order);

        var unitOfWork = new UnitOfWorkStub(new ConcurrencyException("Concurrency conflict."));

        var handler = new ConfirmOrderHandler(repository, unitOfWork);

        var command = new ConfirmOrderCommand(order.Id);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(result.IsSuccess);

        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);

        Assert.Equal("Concurrency conflict.", result.Error);

        Assert.Equal(1, unitOfWork.SaveChangesCallCount);
    }
}