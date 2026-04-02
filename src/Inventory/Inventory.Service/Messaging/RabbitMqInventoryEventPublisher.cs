using System.Text;
using Inventory.Service.Domain;
using Microsoft.Extensions.Logging;
using OrderManagement.Contracts.Events;
using RabbitMQ.Client;

namespace Inventory.Service.Messaging;

public sealed class RabbitMqInventoryEventPublisher(
    IConnection connection,
    Microsoft.Extensions.Options.IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqInventoryEventPublisher> logger)
    : IInventoryEventPublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        using var channel = connection.CreateModel();
        DeclareTopology(channel, options.Value);
        var logContext = IntegrationEventLogContext.FromJson(message.Payload);

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.Type = message.Type;
        properties.MessageId = message.Id.ToString();

        var body = Encoding.UTF8.GetBytes(message.Payload);

        channel.BasicPublish(options.Value.EventExchange, message.RoutingKey, properties, body);
        logger.LogInformation(
            "Published {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId} RoutingKey {RoutingKey}",
            message.Type,
            logContext.OrderId,
            logContext.CustomerId,
            logContext.CorrelationId,
            message.RoutingKey);
        return Task.CompletedTask;
    }

    public static void DeclareTopology(IModel channel, RabbitMqOptions options)
    {
        channel.ExchangeDeclare(options.CommandExchange, ExchangeType.Direct, durable: true);
        channel.ExchangeDeclare(options.EventExchange, ExchangeType.Topic, durable: true);
        channel.ExchangeDeclare(options.DeadLetterExchange, ExchangeType.Direct, durable: true);

        channel.QueueDeclare(
            queue: options.OrderSubmittedQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object>
            {
                ["x-dead-letter-exchange"] = options.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = RabbitMqTopology.OrderSubmittedDeadLetterRoutingKey
            });

        channel.QueueBind(
            queue: options.OrderSubmittedQueue,
            exchange: options.EventExchange,
            routingKey: RabbitMqRoutingKeys.OrderSubmitted);

        channel.QueueDeclare(
            queue: RabbitMqTopology.OrderSubmittedDeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false);

        channel.QueueBind(
            queue: RabbitMqTopology.OrderSubmittedDeadLetterQueue,
            exchange: options.DeadLetterExchange,
            routingKey: RabbitMqTopology.OrderSubmittedDeadLetterRoutingKey);
    }
}
