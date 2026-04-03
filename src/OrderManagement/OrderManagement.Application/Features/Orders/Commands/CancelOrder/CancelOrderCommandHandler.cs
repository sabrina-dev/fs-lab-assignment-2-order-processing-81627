using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;

namespace OrderManagement.Application.Features.Orders.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<CancelOrderCommand, bool>
{
    public async Task<bool> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.FirstOrDefaultAsync(order => order.Id == request.OrderId, cancellationToken);
        if (order is null)
        {
            return false;
        }

        if (order.Status is OrderManagement.Domain.Enums.OrderStatus.Completed or OrderManagement.Domain.Enums.OrderStatus.Failed)
        {
            return false;
        }

        order.MarkFailed(request.Reason);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
