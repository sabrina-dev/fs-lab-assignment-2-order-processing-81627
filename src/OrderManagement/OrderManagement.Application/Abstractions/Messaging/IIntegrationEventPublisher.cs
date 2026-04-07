using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions.Messaging;

public interface IIntegrationEventPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
