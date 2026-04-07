namespace Inventory.Service.Domain;

public sealed class InventoryReservationItem
{
    public Guid Id { get; set; }
    public Guid ReservationId { get; set; }
    public InventoryReservation Reservation { get; set; } = null!;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int RequestedQuantity { get; set; }
    public int ReservedQuantity { get; set; }
}
