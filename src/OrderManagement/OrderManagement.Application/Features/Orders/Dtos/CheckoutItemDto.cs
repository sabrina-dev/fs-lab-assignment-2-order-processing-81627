namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class CheckoutItemDto
{
    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
