namespace OrderManagement.Domain.Entities;

public sealed class ProductReadModel
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int AvailableQuantity { get; set; }
    public bool IsActive { get; set; }
}
