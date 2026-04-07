using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Features.Orders.Commands.RejectPayment;

public sealed class RejectPaymentCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<RejectPaymentCommand>
{
    public async Task Handle(RejectPaymentCommand command, CancellationToken cancellationToken)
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

        order.RecordPaymentFailed(command.Reason, command.PaymentReference);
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
