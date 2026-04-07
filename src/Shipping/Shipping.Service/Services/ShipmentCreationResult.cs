namespace Shipping.Service.Services;

public sealed class ShipmentCreationResult
{
    public bool IsSuccess { get; init; }
    public string ShipmentReference { get; init; } = string.Empty;
    public string TrackingNumber { get; init; } = string.Empty;
    public DateTimeOffset EstimatedDispatchAtUtc { get; init; }
    public string CarrierName { get; init; } = string.Empty;
    public string? FailureReason { get; init; }
}
