using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrderStatus;

public sealed class GetOrderStatusQueryHandler(IApplicationDbContext dbContext, IMapper mapper)
    : IRequestHandler<GetOrderStatusQuery, OrderStatusDto?>
{
    public async Task<OrderStatusDto?> Handle(GetOrderStatusQuery request, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(entity => entity.Id == request.OrderId, cancellationToken);

        return order is null ? null : mapper.Map<OrderStatusDto>(order);
    }
}
