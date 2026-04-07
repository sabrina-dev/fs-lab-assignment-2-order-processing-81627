using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Persistence;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Enums;

namespace OrderManagement.Application.Features.Orders.Commands.ProcessInventoryResult;

public sealed class ProcessInventoryResultCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<ProcessInventoryResultCommandHandler> logger)
    : IRequestHandler<ProcessInventoryResultCommand>
{
    public async Task Handle(ProcessInventoryResultCommand command, CancellationToken cancellationToken)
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

        if (command.IsSuccess && !string.IsNullOrWhiteSpace(command.ReservationId))
        {
            logger.LogInformation(
                "Processing inventory success for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} CorrelationId {CorrelationId}",
                command.OrderId,
                command.CustomerId,
                command.EventType,
                order.Id);

            var shouldPublishPaymentRequest = false;

            if (order.Status == OrderStatus.Submitted)
            {
                order.MarkInventoryPending();
            }

            if (order.Status == OrderStatus.InventoryPending)
            {
                order.RecordInventoryConfirmed(command.ReservationId);
                order.MarkPaymentPending();
                shouldPublishPaymentRequest = true;
            }
            else if (order.Status == OrderStatus.InventoryConfirmed)
            {
                order.MarkPaymentPending();
                shouldPublishPaymentRequest = true;
            }
            else
            {
                logger.LogInformation(
                    "Skipping stale inventory success for OrderId {OrderId} CustomerId {CustomerId} CurrentStatus {CurrentStatus} EventType {EventType} CorrelationId {CorrelationId}",
                    command.OrderId,
                    command.CustomerId,
                    order.Status,
                    command.EventType,
                    order.Id);
            }

            if (shouldPublishPaymentRequest)
            {
                dbContext.OutboxMessages.Add(OutboxMessage.Create(
                    new PaymentProcessingRequestedIntegrationEvent
                    {
                        CorrelationId = order.Id.ToString(),
                        OrderId = order.Id,
                        OrderNumber = order.OrderNumber,
                        ReservationId = command.ReservationId,
                        CustomerId = order.CustomerId,
                        CustomerName = order.CustomerName,
                        CustomerEmail = order.CustomerEmail,
                        Amount = order.TotalAmount,
                        Currency = order.Currency,
                        PaymentMethodToken = order.PaymentMethodToken,
                        CardLast4 = order.CardLast4,
                        ShippingAddress = new ShippingAddressMessage
                        {
                            Line1 = order.ShippingAddress.Line1,
                            Line2 = order.ShippingAddress.Line2,
                            City = order.ShippingAddress.City,
                            State = order.ShippingAddress.State,
                            PostalCode = order.ShippingAddress.PostalCode,
                            Country = order.ShippingAddress.Country
                        },
                        ShipmentItems = order.Items.Select(item => new ShipmentItemMessage
                        {
                            ProductId = item.ProductId,
                            ProductName = item.ProductName,
                            Quantity = item.Quantity
                        }).ToArray()
                    },
                    RabbitMqRoutingKeys.PaymentProcessingRequested));
            }

        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(command.Reason) ? "Inventory check failed." : command.Reason;
            logger.LogWarning(
                "Processing inventory failure for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} Reason {Reason} CorrelationId {CorrelationId}",
                command.OrderId,
                command.CustomerId,
                command.EventType,
                reason,
                order.Id);

            if (order.Status == OrderStatus.Submitted)
            {
                order.MarkInventoryPending();
            }

            if (order.Status == OrderStatus.InventoryPending)
            {
                order.RecordInventoryFailed(reason);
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
                    "Skipping stale inventory failure for OrderId {OrderId} CustomerId {CustomerId} CurrentStatus {CurrentStatus} EventType {EventType} CorrelationId {CorrelationId}",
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
