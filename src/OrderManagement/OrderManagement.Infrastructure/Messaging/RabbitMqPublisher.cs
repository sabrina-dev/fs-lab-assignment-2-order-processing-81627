using System.Text;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Messaging;
using OrderManagement.Contracts.Events;
using OrderManagement.Domain.Entities;
using RabbitMQ.Client;

namespace OrderManagement.Infrastructure.Messaging;

public sealed class RabbitMqPublisher(
    IConnection connection,
    Microsoft.Extensions.Options.IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqPublisher> logger)
    : IIntegrationEventPublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        using var channel = connection.CreateModel();
        DeclareBaseTopology(channel, options.Value);
        var logContext = IntegrationEventLogContext.FromJson(message.Payload);

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.Type = message.Type;
        properties.MessageId = message.Id.ToString();

        var body = Encoding.UTF8.GetBytes(message.Payload);

        channel.BasicPublish(
            exchange: ResolveExchange(message.RoutingKey, options.Value),
            routingKey: message.RoutingKey,
            basicProperties: properties,
            body: body);

        logger.LogInformation(
            "Published {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId} RoutingKey {RoutingKey}",
            message.Type,
            logContext.OrderId,
            logContext.CustomerId,
            logContext.CorrelationId,
            message.RoutingKey);

        return Task.CompletedTask;
    }

    public static void DeclareBaseTopology(IModel channel, RabbitMqOptions options)
    {
        channel.ExchangeDeclare(options.CommandExchange, ExchangeType.Direct, durable: true);
        channel.ExchangeDeclare(options.EventExchange, ExchangeType.Topic, durable: true);
        channel.ExchangeDeclare(options.DeadLetterExchange, ExchangeType.Direct, durable: true);
    }

    private static string ResolveExchange(string routingKey, RabbitMqOptions options)
    {
        return routingKey switch
        {
            RabbitMqRoutingKeys.InventoryCheckRequested or
            RabbitMqRoutingKeys.PaymentProcessingRequested or
            RabbitMqRoutingKeys.ShippingRequested => options.CommandExchange,
            _ => options.EventExchange
        };
    }
}
