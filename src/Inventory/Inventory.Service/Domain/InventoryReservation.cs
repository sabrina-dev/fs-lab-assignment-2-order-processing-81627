namespace Inventory.Service.Domain;

public sealed class InventoryReservation
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public InventoryReservationStatus Status { get; set; }
    public string? ReservationReference { get; set; }
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public List<InventoryReservationItem> Items { get; set; } = [];
}
