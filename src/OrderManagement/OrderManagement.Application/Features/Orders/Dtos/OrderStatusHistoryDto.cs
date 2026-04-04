namespace OrderManagement.Application.Features.Orders.Dtos;

public sealed class OrderStatusHistoryDto
{
    public string Status { get; set; } = string.Empty;

    public string? FailureReason { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; }
}
