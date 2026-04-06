using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderManagement.Application.Features.Orders.Commands.ProcessInventoryResult;
using OrderManagement.Application.Features.Orders.Commands.ProcessPaymentResult;
using OrderManagement.Application.Features.Orders.Commands.FailShipping;
using OrderManagement.Application.Features.Orders.Commands.MarkShippingCreated;
using OrderManagement.Contracts.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderManagement.Infrastructure.Messaging;

public sealed class OrderWorkflowConsumerBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConnection connection,
    IOptions<RabbitMqOptions> options,
    ILogger<OrderWorkflowConsumerBackgroundService> logger)
    : BackgroundService
{
    private IModel? _channel;
    private readonly List<string> _consumerTags = [];

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = connection.CreateModel();
        RabbitMqPublisher.DeclareBaseTopology(_channel, options.Value);
        DeclareConsumerTopology(_channel, options.Value);
        _channel.BasicQos(0, options.Value.PrefetchCount, false);

        RegisterConsumer<InventoryCheckCompletedIntegrationEvent>(
            options.Value.InventoryCheckCompletedQueue,
            async (message, sender, ct) => await sender.Send(
                new ProcessInventoryResultCommand(
                    message.OrderId,
                    message.CustomerId,
                    message.EventId,
                    nameof(InventoryCheckCompletedIntegrationEvent),
                    string.Equals(message.Status, "Confirmed", StringComparison.OrdinalIgnoreCase),
                    message.ReservationId,
                    message.Reason),
                ct),
            stoppingToken);

        RegisterConsumer<PaymentProcessedIntegrationEvent>(
            options.Value.PaymentProcessedQueue,
            async (message, sender, ct) => await sender.Send(
                new ProcessPaymentResultCommand(
                    message.OrderId,
                    message.CustomerId,
                    message.EventId,
                    nameof(PaymentProcessedIntegrationEvent),
                    string.Equals(message.Status, "Approved", StringComparison.OrdinalIgnoreCase),
                    message.ReservationId,
                    message.PaymentReference,
                    message.Reason),
                ct),
            stoppingToken);

        RegisterConsumer<ShippingCreatedIntegrationEvent>(
            options.Value.ShippingCreatedQueue,
            async (message, sender, ct) => await sender.Send(
                new MarkShippingCreatedCommand(message.OrderId, message.CustomerId, message.EventId, nameof(ShippingCreatedIntegrationEvent), message.ShipmentReference, message.PaymentReference, message.ReservationId),
                ct),
            stoppingToken);

        RegisterConsumer<ShippingFailedIntegrationEvent>(
            options.Value.ShippingFailedQueue,
            async (message, sender, ct) => await sender.Send(
                new FailShippingCommand(message.OrderId, message.CustomerId, message.EventId, nameof(ShippingFailedIntegrationEvent), message.Reason, message.PaymentReference, message.ReservationId),
                ct),
            stoppingToken);

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        if (_channel is { IsOpen: true })
        {
            foreach (var consumerTag in _consumerTags)
            {
                _channel.BasicCancel(consumerTag);
            }
        }

        _channel?.Dispose();
        base.Dispose();
    }

    private void RegisterConsumer<TMessage>(
        string queueName,
        Func<TMessage, ISender, CancellationToken, Task> handler,
        CancellationToken stoppingToken)
        where TMessage : IntegrationEvent
    {
        var consumer = new AsyncEventingBasicConsumer(_channel!);
        consumer.Received += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var message = JsonSerializer.Deserialize<TMessage>(json, SerializerOptions.Instance);

                if (message is null)
                {
                    logger.LogWarning("Received null payload for queue {QueueName}", queueName);
                    _channel!.BasicReject(eventArgs.DeliveryTag, requeue: false);
                    return;
                }

                logger.LogInformation(
                    "Consumed {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId} QueueName {QueueName}",
                    typeof(TMessage).Name,
                    message switch
                    {
                        InventoryCheckCompletedIntegrationEvent inventory => inventory.OrderId,
                        PaymentProcessedIntegrationEvent payment => payment.OrderId,
                        ShippingCreatedIntegrationEvent shippingCreated => shippingCreated.OrderId,
                        ShippingFailedIntegrationEvent shippingFailed => shippingFailed.OrderId,
                        _ => Guid.Empty
                    },
                    message switch
                    {
                        InventoryCheckCompletedIntegrationEvent inventory => inventory.CustomerId,
                        PaymentProcessedIntegrationEvent payment => payment.CustomerId,
                        ShippingCreatedIntegrationEvent shippingCreated => shippingCreated.CustomerId,
                        ShippingFailedIntegrationEvent shippingFailed => shippingFailed.CustomerId,
                        _ => Guid.Empty
                    },
                    message.CorrelationId,
                    queueName);

                using var scope = scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                await handler(message, sender, stoppingToken);

                _channel!.BasicAck(eventArgs.DeliveryTag, false);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed processing message from queue {QueueName}", queueName);
                _channel!.BasicNack(eventArgs.DeliveryTag, false, false);
            }
        };

        var consumerTag = _channel!.BasicConsume(queueName, false, consumer);
        _consumerTags.Add(consumerTag);
    }

    private static void DeclareConsumerTopology(IModel channel, RabbitMqOptions options)
    {
        DeclareQueue(channel, options.EventExchange, options.DeadLetterExchange, options.InventoryCheckCompletedQueue, RabbitMqRoutingKeys.InventoryCheckCompleted);
        DeclareQueue(channel, options.EventExchange, options.DeadLetterExchange, options.PaymentProcessedQueue, RabbitMqRoutingKeys.PaymentProcessed);
        DeclareQueue(channel, options.EventExchange, options.DeadLetterExchange, options.ShippingCreatedQueue, RabbitMqRoutingKeys.ShippingCreated);
        DeclareQueue(channel, options.EventExchange, options.DeadLetterExchange, options.ShippingFailedQueue, RabbitMqRoutingKeys.ShippingFailed);
    }

    private static void DeclareQueue(
        IModel channel,
        string exchange,
        string deadLetterExchange,
        string queueName,
        string routingKey)
    {
        var deadLetterQueue = $"{queueName}.dlq";
        var deadLetterRoutingKey = $"{routingKey}.dlq";

        channel.QueueDeclare(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object>
            {
                ["x-dead-letter-exchange"] = deadLetterExchange,
                ["x-dead-letter-routing-key"] = deadLetterRoutingKey
            });

        channel.QueueBind(queueName, exchange, routingKey);

        channel.QueueDeclare(
            queue: deadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false);

        channel.QueueBind(deadLetterQueue, deadLetterExchange, deadLetterRoutingKey);
    }
}
