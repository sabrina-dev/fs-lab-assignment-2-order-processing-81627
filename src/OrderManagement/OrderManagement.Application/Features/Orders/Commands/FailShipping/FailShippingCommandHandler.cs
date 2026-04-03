using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Commands.FailShipping;

public sealed class FailShippingCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<FailShippingCommand>
{
    public async Task Handle(FailShippingCommand command, CancellationToken cancellationToken)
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
        var markedFailed = false;

        if (order.Status == OrderStatus.InventoryPending && !string.IsNullOrWhiteSpace(command.ReservationId))
        {
            order.RecordInventoryConfirmed(command.ReservationId);
            order.MarkPaymentPending();
        }
        else if (order.Status == OrderStatus.InventoryConfirmed)
        {
            order.MarkPaymentPending();
        }

        if (order.Status == OrderStatus.PaymentPending && !string.IsNullOrWhiteSpace(command.PaymentReference))
        {
            order.RecordPaymentApproved(command.PaymentReference);
            order.MarkShippingPending();
        }
        else if (order.Status == OrderStatus.PaymentApproved)
        {
            order.MarkShippingPending();
        }

        if (order.Status == OrderStatus.ShippingPending)
        {
            order.RecordShippingFailed(command.Reason);
            order.MarkFailed(command.Reason);
            markedFailed = true;
        }
        else if (order.Status is OrderStatus.ShippingFailed or OrderStatus.Failed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (!markedFailed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new OrderFailedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = command.CustomerId,
                Reason = command.Reason
            },
            RabbitMqRoutingKeys.OrderFailed));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
