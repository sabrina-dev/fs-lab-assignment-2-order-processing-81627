using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Application.Features.Orders.Commands.CreateShipment;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Commands.ProcessPaymentResult;

public sealed class ProcessPaymentResultCommandHandler(
    IApplicationDbContext dbContext,
    ISender sender,
    ILogger<ProcessPaymentResultCommandHandler> logger)
    : IRequestHandler<ProcessPaymentResultCommand>
{
    public async Task Handle(ProcessPaymentResultCommand command, CancellationToken cancellationToken)
    {
        if (await dbContext.InboxMessages.AnyAsync(message => message.EventId == command.EventId, cancellationToken))
        {
            return;
        }

        var order = await dbContext.Orders
            .Include(entity => entity.Items)
            .FirstOrDefaultAsync(entity => entity.Id == command.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        dbContext.InboxMessages.Add(InboxMessage.Create(command.EventId, command.EventType));

        if (command.IsSuccess && !string.IsNullOrWhiteSpace(command.PaymentReference))
        {
            logger.LogInformation(
                "Processing payment success for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} PaymentReference {PaymentReference} CorrelationId {CorrelationId}",
                command.OrderId,
                command.CustomerId,
                command.EventType,
                command.PaymentReference,
                order.Id);

            if (order.Status == OrderStatus.InventoryPending && !string.IsNullOrWhiteSpace(command.ReservationId))
            {
                order.RecordInventoryConfirmed(command.ReservationId);
                order.MarkPaymentPending();
            }
            else if (order.Status == OrderStatus.InventoryConfirmed)
            {
                order.MarkPaymentPending();
            }

            if (order.Status == OrderStatus.PaymentPending)
            {
                order.RecordPaymentApproved(command.PaymentReference);

                var shipmentCreated = await sender.Send(new CreateShipmentCommand(order.Id, command.PaymentReference), cancellationToken);
                if (!shipmentCreated)
                {
                    logger.LogWarning(
                        "Failed to create shipping request for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} CorrelationId {CorrelationId}",
                        order.Id,
                        order.CustomerId,
                        nameof(ShippingRequestedIntegrationEvent),
                        order.Id);
                }
            }
            else
            {
                logger.LogInformation(
                    "Skipping stale payment success for OrderId {OrderId} CustomerId {CustomerId} CurrentStatus {CurrentStatus} EventType {EventType} CorrelationId {CorrelationId}",
                    command.OrderId,
                    command.CustomerId,
                    order.Status,
                    command.EventType,
                    order.Id);
            }
        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(command.Reason) ? "Payment rejected." : command.Reason;
            logger.LogWarning(
                "Processing payment failure for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} Reason {Reason} CorrelationId {CorrelationId}",
                command.OrderId,
                command.CustomerId,
                command.EventType,
                reason,
                order.Id);

            if (order.Status == OrderStatus.InventoryPending && !string.IsNullOrWhiteSpace(command.ReservationId))
            {
                order.RecordInventoryConfirmed(command.ReservationId);
                order.MarkPaymentPending();
            }
            else if (order.Status == OrderStatus.InventoryConfirmed)
            {
                order.MarkPaymentPending();
            }

            if (order.Status == OrderStatus.PaymentPending)
            {
                order.RecordPaymentFailed(reason, command.PaymentReference);
                order.MarkFailed(reason);

                dbContext.OutboxMessages.Add(OutboxMessage.Create(
                    new OrderFailedIntegrationEvent
                    {
                        CorrelationId = order.Id.ToString(),
                        OrderId = order.Id,
                        OrderNumber = order.OrderNumber,
                        CustomerId = order.CustomerId,
                        Reason = reason
                    },
                    RabbitMqRoutingKeys.OrderFailed));
            }
            else
            {
                logger.LogInformation(
                    "Skipping stale payment failure for OrderId {OrderId} CustomerId {CustomerId} CurrentStatus {CurrentStatus} EventType {EventType} CorrelationId {CorrelationId}",
                    command.OrderId,
                    command.CustomerId,
                    order.Status,
                    command.EventType,
                    order.Id);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
