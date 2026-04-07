using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Contracts.Events;
using Payment.Service.Domain;
using Payment.Service.Messaging;
using Payment.Service.Persistence;

namespace Payment.Service.Services;

public sealed class PaymentProcessor(
    PaymentDbContext dbContext,
    IPaymentDecisionEngine decisionEngine,
    ILogger<PaymentProcessor> logger)
    : IPaymentProcessor
{
    public async Task ProcessAsync(InventoryConfirmedIntegrationEvent message, CancellationToken cancellationToken)
    {
        if (await dbContext.ProcessedMessages.AnyAsync(entry => entry.EventId == message.EventId, cancellationToken))
        {
            logger.LogInformation(
                "Skipping duplicate payment message {EventId} for OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
                message.EventId,
                message.OrderId,
                message.CustomerId,
                message.CorrelationId);
            return;
        }

        var existingPayment = await dbContext.PaymentRecords
            .FirstOrDefaultAsync(record => record.OrderId == message.OrderId, cancellationToken);

        if (existingPayment is not null)
        {
            dbContext.ProcessedMessages.Add(new ProcessedMessage
            {
                Id = Guid.NewGuid(),
                EventId = message.EventId,
                EventType = nameof(InventoryConfirmedIntegrationEvent),
                OrderId = message.OrderId,
                ProcessedAtUtc = DateTimeOffset.UtcNow
            });

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "OrderId {OrderId} CustomerId {CustomerId} already has payment outcome {Status} EventType {EventType} CorrelationId {CorrelationId}",
                message.OrderId,
                message.CustomerId,
                existingPayment.Status,
                nameof(InventoryConfirmedIntegrationEvent),
                message.CorrelationId);
            return;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var correlationId = string.IsNullOrWhiteSpace(message.CorrelationId) ? message.OrderId.ToString() : message.CorrelationId;

        var payment = new PaymentRecord
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            OrderNumber = message.OrderNumber,
            CorrelationId = correlationId,
            ReservationId = message.ReservationId,
            CustomerId = message.CustomerId,
            CustomerName = message.CustomerName,
            CustomerEmail = message.CustomerEmail,
            Amount = message.Amount,
            Currency = message.Currency,
            PaymentMethodToken = message.PaymentMethodToken,
            CardLast4 = message.CardLast4,
            ShippingAddressLine1 = message.ShippingAddress.Line1,
            ShippingAddressLine2 = message.ShippingAddress.Line2,
            ShippingCity = message.ShippingAddress.City,
            ShippingState = message.ShippingAddress.State,
            ShippingPostalCode = message.ShippingAddress.PostalCode,
            ShippingCountry = message.ShippingAddress.Country,
            PaymentReference = string.Empty,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Status = PaymentStatus.Rejected
        };

        var decision = decisionEngine.Decide(payment);
        payment.PaymentReference = decision.PaymentReference;
        payment.Status = decision.IsApproved ? PaymentStatus.Approved : PaymentStatus.Rejected;
        payment.FailureReason = decision.FailureReason;

        dbContext.PaymentRecords.Add(payment);
        dbContext.ProcessedMessages.Add(new ProcessedMessage
        {
            Id = Guid.NewGuid(),
            EventId = message.EventId,
            EventType = nameof(InventoryConfirmedIntegrationEvent),
            OrderId = message.OrderId,
            ProcessedAtUtc = DateTimeOffset.UtcNow
        });

        if (decision.IsApproved)
        {
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(PaymentApprovedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.PaymentApproved,
                Payload = JsonSerializer.Serialize(new PaymentApprovedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = payment.OrderId,
                    OrderNumber = payment.OrderNumber,
                    ReservationId = payment.ReservationId,
                    PaymentReference = payment.PaymentReference,
                    CustomerId = payment.CustomerId,
                    CustomerName = payment.CustomerName,
                    ShippingAddress = new ShippingAddressMessage
                    {
                        Line1 = payment.ShippingAddressLine1,
                        Line2 = payment.ShippingAddressLine2,
                        City = payment.ShippingCity,
                        State = payment.ShippingState,
                        PostalCode = payment.ShippingPostalCode,
                        Country = payment.ShippingCountry
                    },
                    Items = message.ShipmentItems
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(PaymentProcessedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.PaymentProcessed,
                Payload = JsonSerializer.Serialize(new PaymentProcessedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = payment.OrderId,
                    OrderNumber = payment.OrderNumber,
                    CustomerId = payment.CustomerId,
                    ReservationId = payment.ReservationId,
                    Status = "Approved",
                    PaymentReference = payment.PaymentReference
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(PaymentRejectedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.PaymentRejected,
                Payload = JsonSerializer.Serialize(new PaymentRejectedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = payment.OrderId,
                    OrderNumber = payment.OrderNumber,
                    CustomerId = payment.CustomerId,
                    ReservationId = payment.ReservationId,
                    PaymentReference = payment.PaymentReference,
                    Reason = payment.FailureReason ?? "Payment rejected."
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });

            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = nameof(PaymentProcessedIntegrationEvent),
                RoutingKey = RabbitMqRoutingKeys.PaymentProcessed,
                Payload = JsonSerializer.Serialize(new PaymentProcessedIntegrationEvent
                {
                    EventId = Guid.NewGuid(),
                    CorrelationId = correlationId,
                    OccurredAtUtc = DateTimeOffset.UtcNow,
                    OrderId = payment.OrderId,
                    OrderNumber = payment.OrderNumber,
                    CustomerId = payment.CustomerId,
                    ReservationId = payment.ReservationId,
                    Status = "Rejected",
                    PaymentReference = payment.PaymentReference,
                    Reason = payment.FailureReason
                }, SerializerOptions.Instance),
                OccurredAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed payment for OrderId {OrderId} CustomerId {CustomerId} EventType {EventType} Status {Status} PaymentReference {PaymentReference} CorrelationId {CorrelationId}",
            payment.OrderId,
            payment.CustomerId,
            nameof(InventoryConfirmedIntegrationEvent),
            payment.Status,
            payment.PaymentReference,
            correlationId);
    }
}
