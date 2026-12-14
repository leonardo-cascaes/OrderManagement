using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Interfaces.Repositories;
using OrderManagement.Application.Orders.Commands.CancelOrder;
using OrderManagement.Application.Orders.Commands.CreateOrder;
using OrderManagement.Application.Persistence;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.IntegrationTests.TestSupport.Factories;

namespace OrderManagement.IntegrationTests.Orders.CancelOrder;

public class CancelOrderLifecycleTests
{
    [Fact]
    public async Task CreateThenCancel_ShouldRestoreProductStock_AndPersistCancelledOrder()
    {
        // Arrange
        using var factory = new SqliteWebApplicationFactory();

        Guid customerId;
        Guid productId;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var customerRepository = scope.ServiceProvider
                .GetRequiredService<ICustomerRepository>();

            var productRepository = scope.ServiceProvider
                .GetRequiredService<IProductRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var customer = new Customer("John Doe", "john@example.com");

            var product = new Product("Mechanical Keyboard", 299.90m, 10);

            customerRepository.Add(customer);
            productRepository.Add(product);

            await unitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);

            customerId = customer.Id;
            productId = product.Id;
        }

        // Act - Create Order
        Guid orderId;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider
                .GetRequiredService<ISender>();

            var result = await sender.Send(new CreateOrderCommand(customerId, productId, 2), TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);

            orderId = result.Value!.Id;
        }

        // Assert - Stock after creation
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var product = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(product => product.Id == productId, TestContext.Current.CancellationToken);

            Assert.Equal(8, product.Stock);
        }

        // Act - Cancel Order
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider
                .GetRequiredService<ISender>();

            var result = await sender.Send(new CancelOrderCommand(orderId), TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);

            Assert.Equal(OrderStatus.Cancelled, result.Value!.Status);
        }

        // Assert - Final persisted state
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var product = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(product => product.Id == productId, TestContext.Current.CancellationToken);

            var order = await dbContext.Orders
                .AsNoTracking()
                .SingleAsync(order => order.Id == orderId, TestContext.Current.CancellationToken);

            Assert.Equal(10, product.Stock);
            Assert.Equal(OrderStatus.Cancelled, order.Status);
        }
    }

    [Fact]
    public async Task CancelOrder_ShouldRestoreStock_WhenOrderHasMultipleItems()
    {
        // Arrange
        using var factory = new SqliteWebApplicationFactory();

        Guid orderId;
        Guid keyboardId;
        Guid mouseId;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var customer = new Customer("John Doe", "john@example.com");

            var keyboard = new Product("Mechanical Keyboard", 299.90m, 10);

            var mouse = new Product("Gaming Mouse", 149.90m, 20);

            // Simulate stock already reserved by order creation.
            keyboard.RemoveStock(5);
            mouse.RemoveStock(4);

            var order = new Order(customer.Id);

            order.AddItem(keyboard.Id, 2, keyboard.Price);
            order.AddItem(keyboard.Id, 3, keyboard.Price);
            order.AddItem(mouse.Id, 4, mouse.Price);

            dbContext.Customers.Add(customer);
            dbContext.Products.AddRange(keyboard, mouse);
            dbContext.Orders.Add(order);

            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

            orderId = order.Id;
            keyboardId = keyboard.Id;
            mouseId = mouse.Id;
        }

        // Act
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider
                .GetRequiredService<ISender>();

            var result = await sender.Send(new CancelOrderCommand(orderId), TestContext.Current.CancellationToken);

            Assert.True(result.IsSuccess);
            Assert.Equal(OrderStatus.Cancelled, result.Value!.Status);
        }

        // Assert
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var keyboard = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(product => product.Id == keyboardId, TestContext.Current.CancellationToken);

            var mouse = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(
                    product => product.Id == mouseId, TestContext.Current.CancellationToken);

            Assert.Equal(10, keyboard.Stock);
            Assert.Equal(20, mouse.Stock);
        }
    }

    [Fact]
    public async Task CancelOrder_ShouldRollbackAllChanges_WhenProductUpdateFails()
    {
        // Arrange
        using var factory = new SqliteWebApplicationFactory();

        Guid orderId;
        Guid productId;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var customerRepository = scope.ServiceProvider
                .GetRequiredService<ICustomerRepository>();

            var productRepository = scope.ServiceProvider
                .GetRequiredService<IProductRepository>();

            var orderRepository = scope.ServiceProvider
                .GetRequiredService<IOrderRepository>();

            var unitOfWork = scope.ServiceProvider
                .GetRequiredService<IUnitOfWork>();

            var customer = new Customer("John Doe", "john@example.com");

            var product = new Product("Mechanical Keyboard", 299.90m, 8);

            var order = new Order(customer.Id);
            order.AddItem(product.Id, 2, product.Price);

            customerRepository.Add(customer);
            productRepository.Add(product);
            orderRepository.Add(order);

            await unitOfWork.SaveChangesAsync(
                TestContext.Current.CancellationToken);

            orderId = order.Id;
            productId = product.Id;

            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            await dbContext.Database.ExecuteSqlRawAsync(
                """
                    CREATE TRIGGER fail_product_stock_update
                    BEFORE UPDATE OF stock ON products
                    BEGIN
                        SELECT RAISE(ABORT, 'Simulated stock update failure');
                    END;
                """,
                TestContext.Current.CancellationToken);
        }

        // Act
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider
                .GetRequiredService<ISender>();

            await Assert.ThrowsAsync<DbUpdateException>(
                async () =>
                {
                    await sender.Send(
                        new CancelOrderCommand(orderId),
                        TestContext.Current.CancellationToken);
                });
        }

        // Assert
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<OrderManagementDbContext>();

            var persistedOrder = await dbContext.Orders
                .AsNoTracking()
                .SingleAsync(order => order.Id == orderId, TestContext.Current.CancellationToken);

            var persistedProduct = await dbContext.Products
                .AsNoTracking()
                .SingleAsync(product => product.Id == productId, TestContext.Current.CancellationToken);

            Assert.Equal(OrderStatus.Pending, persistedOrder.Status);
            Assert.Equal(8, persistedProduct.Stock);
        }
    }
}