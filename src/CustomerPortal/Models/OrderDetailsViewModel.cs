namespace CustomerPortal.Models;

public sealed class OrderDetailsViewModel
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public AddressInputModel ShippingAddress { get; set; } = new();
    public List<CartItemViewModel> Items { get; set; } = [];
    public List<OrderTimelineItemViewModel> History { get; set; } = [];
}
