using OrderManagement.Application.Products.Queries.GetProducts;
using OrderManagement.Application.Tests.TestSupport.Stubs;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Tests.Products.GetProducts;

public class GetProductsTests
{
    [Fact]
    public async Task Handle_ShouldReturnProducts_WhenProductsExist()
    {
        // Arrange
        var products = new List<Product>
        {
            new("Mechanical Keyboard", 299.90m, 10),
            new("Gaming Mouse", 149.90m, 20)
        };

        var repository = new ProductRepositoryStub(products);
        var handler = new GetProductsHandler(repository);

        var query = new GetProductsQuery();

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count);

        Assert.Contains(result.Value, product => product.Name == "Mechanical Keyboard");

        Assert.Contains(result.Value, product => product.Name == "Gaming Mouse");
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyCollection_WhenNoProductsExist()
    {
        // Arrange
        var repository = new ProductRepositoryStub([]);
        var handler = new GetProductsHandler(repository);

        var query = new GetProductsQuery();

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);
    }
}