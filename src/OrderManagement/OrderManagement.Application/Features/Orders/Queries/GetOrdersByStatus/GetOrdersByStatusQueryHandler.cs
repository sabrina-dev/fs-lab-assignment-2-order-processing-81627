using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;

namespace OrderManagement.Application.Features.Orders.Queries.GetOrdersByStatus;

public sealed class GetOrdersByStatusQueryHandler(IApplicationDbContext dbContext, IMapper mapper)
    : IRequestHandler<GetOrdersByStatusQuery, IReadOnlyList<OrderDto>>
{
    public async Task<IReadOnlyList<OrderDto>> Handle(GetOrdersByStatusQuery request, CancellationToken cancellationToken)
    {
        var status = request.Status.Trim();
        var orders = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.Status.ToString() == status)
            .OrderByDescending(order => order.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return mapper.Map<List<OrderDto>>(orders);
    }
}
