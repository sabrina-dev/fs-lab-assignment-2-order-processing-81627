using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Commands.MarkShippingCreated;

public sealed class MarkShippingCreatedCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<MarkShippingCreatedCommand>
{
    public async Task Handle(MarkShippingCreatedCommand command, CancellationToken cancellationToken)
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
        var markedCompleted = false;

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
            order.RecordShippingCreated(command.ShipmentReference);
            order.MarkCompleted();
            markedCompleted = true;
        }
        else if (order.Status is OrderStatus.ShippingCreated or OrderStatus.Completed)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (!markedCompleted)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        dbContext.OutboxMessages.Add(OutboxMessage.Create(
            new OrderCompletedIntegrationEvent
            {
                CorrelationId = order.Id.ToString(),
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                CustomerId = command.CustomerId
            },
            RabbitMqRoutingKeys.OrderCompleted));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
