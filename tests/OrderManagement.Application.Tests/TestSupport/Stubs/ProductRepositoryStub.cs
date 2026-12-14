using OrderManagement.Application.Interfaces.Repositories;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Tests.TestSupport.Stubs;

internal sealed class ProductRepositoryStub : IProductRepository
{
    private readonly List<Product> _products = [];

    public Product? AddedProduct { get; private set; }

    public int AddCallCount { get; private set; }

    public ProductRepositoryStub()
    {
    }

    public ProductRepositoryStub(Product product)
    {
        _products.Add(product);
    }

    public ProductRepositoryStub(IReadOnlyCollection<Product> products)
    {
        _products.AddRange(products);
    }

    public Task<Product?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = _products.FirstOrDefault(product => product.Id == id);

        return Task.FromResult(product);
    }

    public Task<IReadOnlyCollection<Product>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Product> products = _products.ToArray();

        return Task.FromResult(products);
    }

    public void Add(Product product)
    {
        AddedProduct = product;
        AddCallCount++;

        _products.Add(product);
    }
}