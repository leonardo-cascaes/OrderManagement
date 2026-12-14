using MediatR;
using OrderManagement.Application.Common;
using OrderManagement.Application.Common.Exceptions;
using OrderManagement.Application.Interfaces.Repositories;
using OrderManagement.Application.Persistence;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Orders.Commands.CancelOrder;

public class CancelOrderHandler : IRequestHandler<CancelOrderCommand, Result<Order>>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CancelOrderHandler(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork
    )
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Order>> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _orderRepository.GetByIdAsync(request.Id, cancellationToken);

        if (order is null)
        {
            return Result<Order>.Failure("Order not found.", ResultErrorType.NotFound);
        }

        var productsToRestore = new List<(Product Product, int Quantity)>();

        foreach (var item in order.OrderItems)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId, cancellationToken);

            if (product is null)
            {
                return Result<Order>.Failure("A product associated with the order was not found.", ResultErrorType.Conflict);
            }

            productsToRestore.Add((product, item.Quantity));
        }

        try
        {
            order.Cancel();
        }
        catch (InvalidOperationException exception)
        {
            return Result<Order>.Failure(exception.Message, ResultErrorType.Conflict);
        }

        foreach (var (product, quantity) in productsToRestore)
        {
            product.AddStock(quantity);
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException exception)
        {
            return Result<Order>.Failure(exception.Message, ResultErrorType.Conflict);
        }

        return Result<Order>.Success(order);
    }
}