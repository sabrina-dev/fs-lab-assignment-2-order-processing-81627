using OrderManagement.Contracts.Events;

namespace Shipping.Service.Services;

public interface IShipmentFactory
{
    ShipmentCreationResult Create(PaymentApprovedIntegrationEvent message);
}
