namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class CustomerOrderListItemDto
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }
}
