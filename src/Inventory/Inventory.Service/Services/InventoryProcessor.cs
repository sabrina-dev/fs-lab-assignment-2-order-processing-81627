using System.Text.Json;
using Inventory.Service.Domain;
using Inventory.Service.Messaging;
using Inventory.Service.Persistence;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Contracts.Events;

namespace Inventory.Service.Services;

public sealed class InventoryProcessor(InventoryDbContext dbContext, ILogger<InventoryProcessor> logger)
    : IInventoryProcessor
{
    public async Task ProcessAsync(OrderSubmittedIntegrationEvent message, CancellationToken cancellationToken)
    {
        if (await dbContext.ProcessedMessages.AnyAsync(entry => entry.EventId == message.EventId, cancellationToken))
        {
            logger.LogInformation(
                "Skipping duplicate inventory message {EventId} for OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
                message.EventId,
                message.OrderId,
                message.CustomerId,
                message.CorrelationId);
            return;
        }

        var existingReservation = await dbContext.InventoryReservations
            .Include(reservation => reservation.Items)
            .FirstOrDefaultAsync(reservation => reservation.OrderId == message.OrderId, cancellationToken);

        if (existingReservation is not null)
        {
            dbContext.ProcessedMessages.Add(new ProcessedMessage
            {
                Id = Guid.NewGuid(),
                EventId = message.EventId,
                EventType = nameof(OrderSubmittedIntegrationEvent),
                OrderId = message.OrderId,
                ProcessedAtUtc = DateTimeOffset.UtcNow
            });

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "OrderId {OrderId} CustomerId {CustomerId} already has reservation state {Status} EventType {EventType} CorrelationId {CorrelationId}",
                message.OrderId,
                message.CustomerId,
                existingReservation.Status,
                nameof(OrderSubmittedIntegrationEvent),
                message.CorrelationId);
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var productIds = message.Items.Select(item => item.ProductId).Distinct().ToList();
        var inventoryRecords = await dbContext.InventoryRecords
            .Where(record => productIds.Contains(record.Id))
            .ToDictionaryAsync(record => record.Id, cancellationToken);

        var reservation = new InventoryReservation
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = string.IsNullOrWhiteSpace(message.CorrelationId) ? message.OrderId.ToString() : message.CorrelationId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var failures = new List<string>();

        foreach (var item in message.Items)
        {
            inventoryRecords.TryGetValue(item.ProductId, out var record);

            var reservationItem = new InventoryReservationItem
            {
                Id = Guid.NewGuid(),
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                RequestedQuantity = item.Quantity,
                ReservedQuantity = 0
            };

            if (record is null)
            {
                failures.Add($"{item.ProductName}: product not found");
                reservation.Items.Add(reservationItem);
                continue;
            }

            if (!record.CanReserve(item.Quantity))
            {
                failures.Add($"{record.ProductName}: requested {item.Quantity}, available {record.QuantityAvailable}");
                reservation.Items.Add(reservationItem);
                continue;
            }

            reservationItem.ReservedQuantity = item.Quantity;
            reservation.Items.Add(reservationItem);
        }

        if (failures.Count == 0)
        {
            foreach (var item in reservation.Items)
            {
                inventoryRecords[item.ProductId].Reserve(item.ReservedQuantity);
            }

            reservation.Status = InventoryReservationStatus.Reserved;
            reservation.ReservationReference = $"INV-RES-{Random.Shared.Next(100000, 999999)}";

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(InventoryConfirmedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.InventoryConfirmed,
                Payload = JsonSerializer.Serialize(new InventoryConfirmedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = reservation.CorrelationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = reservation.OrderId,
                    OrderNumber = reservation.OrderNumber,
                    ReservationId = reservation.ReservationReference,
                    CustomerId = message.CustomerId,
                    CustomerName = message.CustomerName,
                    CustomerEmail = message.CustomerEmail,
                    Amount = message.TotalAmount,
                    Currency = message.Currency,
                    PaymentMethodToken = message.PaymentMethodToken,
                    CardLast4 = message.CardLast4,
                    ShippingAddress = message.ShippingAddress,
                    ShipmentItems = message.ShipmentItems
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(InventoryCheckCompletedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.InventoryCheckCompleted,
                Payload = JsonSerializer.Serialize(new InventoryCheckCompletedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = reservation.CorrelationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = reservation.OrderId,
                    OrderNumber = reservation.OrderNumber,
                    CustomerId = message.CustomerId,
                    Status = "Confirmed",
                    ReservationId = reservation.ReservationReference
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            reservation.Status = InventoryReservationStatus.Failed;
            reservation.FailureReason = string.Join("; ", failures);

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(InventoryFailedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.InventoryFailed,
                Payload = JsonSerializer.Serialize(new InventoryFailedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = reservation.CorrelationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = reservation.OrderId,
                    OrderNumber = reservation.OrderNumber,
                    CustomerId = message.CustomerId,
                    Reason = reservation.FailureReason
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(InventoryCheckCompletedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.InventoryCheckCompleted,
                Payload = JsonSerializer.Serialize(new InventoryCheckCompletedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = reservation.CorrelationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = reservation.OrderId,
                    OrderNumber = reservation.OrderNumber,
                    CustomerId = message.CustomerId,
                    Status = "Failed",
                    Reason = reservation.FailureReason
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }

        dbContext.InventoryReservations.Add(reservation);
        dbContext.ProcessedMessages.Add(new ProcessedMessage
        {
            Id = Guid.NewGuid(),
            EventId = message.EventId,
            EventType = nameof(OrderSubmittedIntegrationEvent),
            OrderId = message.OrderId,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Inventory request processed for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} Status {Status} CorrelationId {CorrelationId}",
            message.OrderId,
            message.CustomerId,
            nameof(OrderSubmittedIntegrationEvent),
            reservation.Status,
            reservation.CorrelationId);
    }
}
