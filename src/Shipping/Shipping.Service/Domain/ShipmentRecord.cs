namespace Shipping.Service.Domain;

public sealed class ShipmentRecord
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string PaymentReference { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string ShipmentReference { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public DateTimeOffset EstimatedDispatchAtUtc { get; set; }
    public string DestinationCountry { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public List<ShipmentItemRecord> Items { get; set; } = [];
}
