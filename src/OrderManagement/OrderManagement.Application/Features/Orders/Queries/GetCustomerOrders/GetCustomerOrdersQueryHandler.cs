using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetCustomerOrders;

public sealed class GetCustomerOrdersQueryHandler(IApplicationDbContext dbContext, IMapper mapper)
    : IRequestHandler<GetCustomerOrdersQuery, IReadOnlyList<CustomerOrderListItemDto>>
{
    public async Task<IReadOnlyList<CustomerOrderListItemDto>> Handle(
        GetCustomerOrdersQuery request,
        CancellationToken cancellationToken)
    {
        var orders = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.CustomerId == request.CustomerId)
            .OrderByDescending(order => order.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<CustomerOrderListItemDto>>(orders);
    }
}
