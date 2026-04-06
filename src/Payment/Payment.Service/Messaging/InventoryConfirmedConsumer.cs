using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OrderManagement.Contracts.Events;
using Payment.Service.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Payment.Service.Messaging;

public sealed class InventoryConfirmedConsumer(
    IServiceScopeFactory scopeFactory,
    IConnection connection,
    IOptions<RabbitMqOptions> options,
    ILogger<InventoryConfirmedConsumer> logger)
    : BackgroundService
{
    private IModel? _channel;
    private string? _consumerTag;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _channel = connection.CreateModel();
        RabbitMqPaymentEventPublisher.DeclareTopology(_channel, options.Value);
        _channel.BasicQos(0, options.Value.PrefetchCount, false);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, eventArgs) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
                var message = JsonSerializer.Deserialize<InventoryConfirmedIntegrationEvent>(json, SerializerOptions.Instance);

                if (message is null)
                {
                    logger.LogWarning("Received null InventoryConfirmed payload.");
                    _channel.BasicReject(eventArgs.DeliveryTag, requeue: false);
                    return;
                }

                logger.LogInformation(
                    "Consumed {EventType} OrderId {OrderId} CustomerId {CustomerId} CorrelationId {CorrelationId}",
                    nameof(InventoryConfirmedIntegrationEvent),
                    message.OrderId,
                    message.CustomerId,
                    message.CorrelationId);

                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IPaymentProcessor>();
                await processor.ProcessAsync(message, stoppingToken);

                _channel.BasicAck(eventArgs.DeliveryTag, false);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Payment consumer failed to process InventoryConfirmed message.");
                _channel?.BasicNack(eventArgs.DeliveryTag, false, false);
            }
        };

        _consumerTag = _channel.BasicConsume(options.Value.InventoryConfirmedQueue, false, consumer);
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
