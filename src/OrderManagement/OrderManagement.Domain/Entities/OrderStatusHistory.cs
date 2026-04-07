using OrderManagement.Domain.Enums;

namespace OrderManagement.Domain.Entities;

public sealed class OrderStatusHistory
{
    private OrderStatusHistory()
    {
    }

    public OrderStatusHistory(Guid orderId, OrderStatus status, string? failureReason, DateTimeOffset changedAtUtc)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Status = status;
        FailureReason = failureReason;
        ChangedAtUtc = changedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public OrderStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
}
