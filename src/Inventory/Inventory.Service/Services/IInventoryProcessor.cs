using OrderManagement.Contracts.Events;

namespace Inventory.Service.Services;

public interface IInventoryProcessor
{
    Task ProcessAsync(OrderSubmittedIntegrationEvent message, CancellationToken cancellationToken);
}
