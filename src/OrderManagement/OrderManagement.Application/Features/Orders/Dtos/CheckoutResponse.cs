namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class CheckoutResponse
{
    public Guid OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
