namespace Inventory.Service.Domain;

public sealed class InventoryRecord
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int QuantityAvailable { get; set; }
    public int QuantityReserved { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }

    public bool CanReserve(int quantity) => quantity > 0 && QuantityAvailable >= quantity;

    public void Reserve(int quantity)
    {
        QuantityAvailable -= quantity;
        QuantityReserved += quantity;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
