namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class CheckoutRequest
{
    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string Currency { get; set; } = "USD";

    public string? PaymentMethodToken { get; set; }

    public string? CardLast4 { get; set; }

    public AddressDto ShippingAddress { get; set; } = new();

    public List<CheckoutItemDto> Items { get; set; } = [];
}
