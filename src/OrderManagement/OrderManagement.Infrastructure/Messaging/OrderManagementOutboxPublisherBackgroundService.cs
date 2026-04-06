using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderManagement.Application.Abstractions.Messaging;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Infrastructure.Messaging;

public sealed class OrderManagementOutboxPublisherBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<OrderManagementOutboxPublisherBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IIntegrationEventPublisher>();

                var messages = await dbContext.OutboxMessages
                    .Where(message => message.ProcessedOnUtc == null)
                    .OrderBy(message => message.OccurredOnUtc)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var message in messages)
                {
                    try
                    {
                        await publisher.PublishAsync(message, stoppingToken);
                        message.MarkProcessed();
                    }
                    catch (Exception exception)
                    {
                        message.MarkFailed(exception.Message);
                        logger.LogError(exception, "Failed to publish order outbox message {MessageId}", message.Id);
                    }
                }

                await dbContext.SaveChangesAsync(stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Order Management outbox loop failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
