using OrderManagement.Contracts.Events;

namespace Shipping.Service.Services;

public interface IShippingProcessor
{
    Task ProcessAsync(PaymentApprovedIntegrationEvent message, CancellationToken cancellationToken);
}
