using System.Text;
using System.Text.Json;
using Inventory.Service.Services;
using Microsoft.Extensions.Options;
using OrderManagement.Contracts.Events;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Inventory.Service.Messaging;

public sealed class OrderSubmittedConsumer(
    IServiceScopeFactory scopeFactory,
    IConnection connection,
    IOptions<RabbitMqOptions> options,
    ILogger<OrderSubmittedConsumer> logger)
    : BackgroundService
{
    private IModel? _channel;
    private string? _consumerTag;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = connection.CreateModel();
        RabbitMqInventoryEventPublisher.DeclareTopology(_channel, options.Value);
        _channel.BasicQos(0, options.Value.PrefetchCount, false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var message = JsonSerializer.Deserialize<OrderSubmittedIntegrationEvent>(json, SerializerOptions.Instance);

                if (message is null)
                {
                    logger.LogWarning("Received null OrderSubmitted payload.");
                    _channel.BasicReject(eventArgs.DeliveryTag, requeue: false);
                    return;
                }

                logger.LogInformation(
                    "Consumed {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
                    nameof(OrderSubmittedIntegrationEvent),
                    message.OrderId,
                    message.CustomerId,
                    message.CorrelationId);

                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IInventoryProcessor>();
                await processor.ProcessAsync(message, stoppingToken);

                _channel.BasicAck(eventArgs.DeliveryTag, false);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Inventory consumer failed to process OrderSubmitted message.");
                _channel?.BasicNack(eventArgs.DeliveryTag, false, false);
            }
        };

        _consumerTag = _channel.BasicConsume(options.Value.OrderSubmittedQueue, false, consumer);
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        if (_channel is { IsOpen: true } && !string.IsNullOrWhiteSpace(_consumerTag))
        {
            _channel.BasicCancel(_consumerTag);
        }

        _channel?.Dispose();
        base.Dispose();
    }
}
