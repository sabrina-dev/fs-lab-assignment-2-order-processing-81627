using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Dtos;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Queries.GetDashboardSummary;

public sealed class GetDashboardSummaryQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var orders = await dbContext.Orders.AsNoTracking().ToListAsync(cancellationToken);

        return new DashboardSummaryDto
        {
            TotalOrders = orders.Count,
            CompletedOrders = orders.Count(order => order.Status == OrderStatus.Completed),
            FailedOrders = orders.Count(order => order.Status == OrderStatus.Failed),
            PendingOrders = orders.Count(order => order.Status is not OrderStatus.Completed and not OrderStatus.Failed),
            OrdersByStatus = orders
                .GroupBy(order => order.Status.ToString())
                .ToDictionary(group => group.Key, group => group.Count())
        };
    }
}
