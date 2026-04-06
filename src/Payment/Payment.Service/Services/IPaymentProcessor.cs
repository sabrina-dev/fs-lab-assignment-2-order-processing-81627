using OrderManagement.Contracts.Events;

namespace Payment.Service.Services;

public interface IPaymentProcessor
{
    Task ProcessAsync(InventoryConfirmedIntegrationEvent message, CancellationToken cancellationToken);
}
