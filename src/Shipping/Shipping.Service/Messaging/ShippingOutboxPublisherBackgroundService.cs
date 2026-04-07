using Microsoft.EntityFrameworkCore;
using Shipping.Service.Persistence;

namespace Shipping.Service.Messaging;

public sealed class ShippingOutboxPublisherBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<ShippingOutboxPublisherBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IShippingEventPublisher>();

                var messages = await dbContext.OutboxMessages
                    .Where(message => message.ProcessedAtUtc == null)
                    .OrderBy(message => message.OccurredAtUtc)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var message in messages)
                {
                    try
                    {
                        await publisher.PublishAsync(message, stoppingToken);
                        message.ProcessedAtUtc = DateTimeOffset.UtcNow;
                        message.Error = null;
                    }
                    catch (Exception exception)
                    {
                        message.Error = exception.Message;
                        logger.LogError(exception, "Failed to publish shipping outbox message {MessageId}", message.Id);
                    }
                }

                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Shipping outbox publisher loop failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
