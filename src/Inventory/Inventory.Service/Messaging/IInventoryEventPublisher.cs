using Inventory.Service.Domain;

namespace Inventory.Service.Messaging;

public interface IInventoryEventPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}
