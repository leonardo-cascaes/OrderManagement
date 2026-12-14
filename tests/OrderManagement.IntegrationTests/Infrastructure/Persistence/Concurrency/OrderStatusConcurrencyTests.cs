using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Domain.Entities;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.IntegrationTests.TestSupport.Factories;

namespace OrderManagement.IntegrationTests.Infrastructure.Persistence.Concurrency;

public class OrderStatusConcurrencyTests
{
    [Fact]
    public async Task SaveChanges_ShouldThrowConcurrencyException_WhenOrderStatusWasModifiedByAnotherContext()
    {
        // Arrange
        using var factory = new SqliteWebApplicationFactory();

        Guid orderId;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var customer = new Customer("John Doe", "john@example.com");

            var order = new Order(customer.Id);

            dbContext.Customers.Add(customer);
            dbContext.Orders.Add(order);

            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            orderId = order.Id;
        }

        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();

        var firstContext = firstScope.ServiceProvider
            .GetRequiredService<OrderManagementDbContext>();

        var secondContext = secondScope.ServiceProvider
            .GetRequiredService<OrderManagementDbContext>();

        var firstOrder = await firstContext.Orders
            .SingleAsync(order => order.Id == orderId, TestContext.Current.CancellationToken);

        var secondOrder = await secondContext.Orders
            .SingleAsync(order => order.Id == orderId, TestContext.Current.CancellationToken);

        // Act
        firstOrder.Confirm();
        secondOrder.Cancel();

        await firstContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        var exception = await Assert.ThrowsAsync<ConcurrencyException>(
            async () =>
            {
                await secondContext.SaveChangesAsync(TestContext.Current.CancellationToken);
            });

        Assert.IsType<DbUpdateConcurrencyException>(exception.InnerException);
    }
}