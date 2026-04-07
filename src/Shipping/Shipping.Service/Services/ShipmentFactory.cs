using Microsoft.Extensions.Options;
using OrderManagement.Contracts.Events;

namespace Shipping.Service.Services;

public sealed class ShipmentFactory(IOptions<ShippingSimulationOptions> options) : IShipmentFactory
{
    public ShipmentCreationResult Create(PaymentApprovedIntegrationEvent message)
    {
        var country = message.ShippingAddress.Country?.Trim().ToUpperInvariant() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(message.ShippingAddress.Line1) ||
            string.IsNullOrWhiteSpace(message.ShippingAddress.City) ||
            string.IsNullOrWhiteSpace(country))
        {
            return new ShipmentCreationResult
            {
                IsSuccess = false,
                FailureReason = "Shipping address is incomplete."
            };
        }

        if (options.Value.FailureCountries.Contains(country))
        {
            return new ShipmentCreationResult
            {
                IsSuccess = false,
                FailureReason = $"Shipping is not supported for destination country '{country}'."
            };
        }

        return new ShipmentCreationResult
        {
            IsSuccess = true,
            CarrierName = options.Value.CarrierName,
            ShipmentReference = $"SHP-{Random.Shared.Next(100000, 999999)}",
            TrackingNumber = $"TRK-{Random.Shared.NextInt64(1000000000, 9999999999)}",
            EstimatedDispatchAtUtc = DateTimeOffset.UtcNow.AddHours(Math.Max(1, options.Value.DispatchLeadHours))
        };
    }
}
