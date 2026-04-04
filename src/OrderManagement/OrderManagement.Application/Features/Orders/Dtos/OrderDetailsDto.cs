namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class OrderDetailsDto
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

    public string InventoryStatus { get; set; } = string.Empty;

    public string? InventoryReservationId { get; set; }

    public string PaymentStatus { get; set; } = string.Empty;

    public string? PaymentReference { get; set; }

    public string ShippingStatus { get; set; } = string.Empty;

    public string? ShipmentReference { get; set; }

    public AddressDto ShippingAddress { get; set; } = new();

    public List<OrderItemDto> Items { get; set; } = [];

    public List<OrderStatusHistoryDto> History { get; set; } = [];
}
