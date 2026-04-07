using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Contracts.Events;
using Shipping.Service.Domain;
using Shipping.Service.Messaging;
using Shipping.Service.Persistence;

namespace Shipping.Service.Services;

public sealed class ShippingProcessor(
    ShippingDbContext dbContext,
    IShipmentFactory shipmentFactory,
    ILogger<ShippingProcessor> logger)
    : IShippingProcessor
{
    public async Task ProcessAsync(PaymentApprovedIntegrationEvent message, CancellationToken cancellationToken)
    {
        if (await dbContext.ProcessedMessages.AnyAsync(entry => entry.EventId == message.EventId, cancellationToken))
        {
            logger.LogInformation(
                "Skipping duplicate shipping message {EventId} for OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
                message.EventId,
                message.OrderId,
                message.CustomerId,
                message.CorrelationId);
            return;
        }

        var existingShipment = await dbContext.ShipmentRecords
            .Include(record => record.Items)
            .FirstOrDefaultAsync(record => record.OrderId == message.OrderId, cancellationToken);

        if (existingShipment is not null)
        {
            dbContext.ProcessedMessages.Add(new ProcessedMessage
            {
                Id = Guid.NewGuid(),
                EventId = message.EventId,
                EventType = nameof(PaymentApprovedIntegrationEvent),
                OrderId = message.OrderId,
                ProcessedAtUtc = DateTimeOffset.UtcNow
            });

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "OrderId {OrderId} CustomerId {CustomerId} already has shipment outcome {Status} EventType {EventType} CorrelationId {CorrelationId}",
                message.OrderId,
                message.CustomerId,
                existingShipment.Status,
                nameof(PaymentApprovedIntegrationEvent),
                message.CorrelationId);
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var correlationId = string.IsNullOrWhiteSpace(message.CorrelationId) ? message.OrderId.ToString() : message.CorrelationId;
        var shipmentResult = shipmentFactory.Create(message);

        var shipment = new ShipmentRecord
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = correlationId,
            PaymentReference = message.PaymentReference ?? string.Empty,
            CustomerId = message.CustomerId,
            CustomerName = message.CustomerName,
            CarrierName = shipmentResult.CarrierName,
            ShipmentReference = shipmentResult.ShipmentReference,
            TrackingNumber = shipmentResult.TrackingNumber,
            EstimatedDispatchAtUtc = shipmentResult.EstimatedDispatchAtUtc,
            DestinationCountry = message.ShippingAddress.Country,
            Status = shipmentResult.IsSuccess ? ShipmentStatus.Created : ShipmentStatus.Failed,
            FailureReason = shipmentResult.FailureReason,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Items = message.Items.Select(item => new ShipmentItemRecord
            {
                Id = Guid.NewGuid(),
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity
            }).ToList()
        };

        dbContext.ShipmentRecords.Add(shipment);
        dbContext.ProcessedMessages.Add(new ProcessedMessage
        {
            Id = Guid.NewGuid(),
            EventId = message.EventId,
            EventType = nameof(PaymentApprovedIntegrationEvent),
            OrderId = message.OrderId,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        });

        if (shipmentResult.IsSuccess)
        {
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(ShippingCreatedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.ShippingCreated,
                Payload = JsonSerializer.Serialize(new ShippingCreatedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = shipment.OrderId,
                    OrderNumber = shipment.OrderNumber,
                    CustomerId = shipment.CustomerId,
                    ReservationId = message.ReservationId,
                    PaymentReference = shipment.PaymentReference,
                    ShipmentReference = shipment.ShipmentReference,
                    TrackingNumber = shipment.TrackingNumber,
                    EstimatedDispatchAtUtc = shipment.EstimatedDispatchAtUtc
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(ShippingFailedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.ShippingFailed,
                Payload = JsonSerializer.Serialize(new ShippingFailedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = shipment.OrderId,
                    OrderNumber = shipment.OrderNumber,
                    CustomerId = shipment.CustomerId,
                    ReservationId = message.ReservationId,
                    PaymentReference = shipment.PaymentReference,
                    Reason = shipment.FailureReason ?? "Shipment creation failed."
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed shipping for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} Status {Status} ShipmentReference {ShipmentReference} CorrelationId {CorrelationId}",
            shipment.OrderId,
            shipment.CustomerId,
            nameof(PaymentApprovedIntegrationEvent),
            shipment.Status,
            shipment.ShipmentReference,
            correlationId);
    }
}
