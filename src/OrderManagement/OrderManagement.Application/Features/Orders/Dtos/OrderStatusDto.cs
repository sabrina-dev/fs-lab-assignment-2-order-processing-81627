namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class OrderStatusDto
{
    public Guid OrderId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }
}
