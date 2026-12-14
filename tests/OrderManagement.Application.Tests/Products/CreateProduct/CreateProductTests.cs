using FluentAssertions;
using OrderManagement.Application.Products.Commands.CreateProduct;
using OrderManagement.Application.Tests.TestSupport.Stubs;

namespace OrderManagement.Application.Tests.Products.CreateProduct;

public class CreateProductTests
{
    [Fact]
    public async Task Should_create_product_and_save_changes()
    {
        // Arrange
        var productRepository = new ProductRepositoryStub();
        var unitOfWork = new UnitOfWorkStub();

        var handler = new CreateProductHandler(productRepository, unitOfWork);

        var command = new CreateProductCommand("Notebook", 3500m, 10);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();

        result.Value.Name.Should().Be("Notebook");
        result.Value.Price.Should().Be(3500m);
        result.Value.Stock.Should().Be(10);

        productRepository.AddedProduct.Should().BeSameAs(result.Value);
        productRepository.AddCallCount.Should().Be(1);

        unitOfWork.SaveChangesCallCount.Should().Be(1);
    }
}