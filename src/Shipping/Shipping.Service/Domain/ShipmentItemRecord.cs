namespace Shipping.Service.Domain;

public sealed class ShipmentItemRecord
{
    public Guid Id { get; set; }
    public Guid ShipmentRecordId { get; set; }
    public ShipmentRecord ShipmentRecord { get; set; } = null!;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
