using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.FailInventory;

public sealed class FailInventoryCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<FailInventoryCommand>
{
    public async Task Handle(FailInventoryCommand command, CancellationToken cancellationToken)
    {
        if (await dbContext.InboxMessages.AnyAsync(message => message.EventId == command.EventId, cancellationToken))
        {
            return;
        }

        var order = await dbContext.Orders
            .FirstOrDefaultAsync(entity => entity.Id == command.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        dbContext.InboxMessages.Add(InboxMessage.Create(command.EventId, command.EventType));

        order.RecordInventoryFailed(command.Reason);
        order.MarkFailed(command.Reason);

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new OrderFailedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = order.CustomerId,
                Reason = command.Reason
            },
            RabbitMqRoutingKeys.OrderFailed));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
