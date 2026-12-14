using OrderManagement.Application.Interfaces.Repositories;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Tests.TestSupport.Stubs;

internal sealed class OrderRepositoryStub : IOrderRepository
{
    private readonly List<Order> _orders = [];

    public Order? AddedOrder { get; private set; }

    public int AddCallCount { get; private set; }

    public OrderRepositoryStub()
    {
    }

    public OrderRepositoryStub(Order order)
    {
        _orders.Add(order);
    }

    public OrderRepositoryStub(IReadOnlyCollection<Order> orders)
    {
        _orders.AddRange(orders);
    }

    public Task<Order?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var order = _orders.FirstOrDefault(order => order.Id == id);

        return Task.FromResult(order);
    }

    public Task<IReadOnlyCollection<Order>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<Order> orders = _orders.ToArray();

        return Task.FromResult(orders);
    }

    public void Add(Order order)
    {
        AddedOrder = order;
        AddCallCount++;

        _orders.Add(order);
    }
}