using OrderManagement.Domain.Enums;

namespace OrderManagement.Domain.Entities;

public sealed class Order
{
    private static readonly Dictionary<OrderStatus, HashSet<OrderStatus>> AllowedTransitions = new()
    {
        [OrderStatus.Submitted] = [OrderStatus.InventoryPending],
        [OrderStatus.InventoryPending] = [OrderStatus.InventoryConfirmed, OrderStatus.InventoryFailed],
        [OrderStatus.InventoryConfirmed] = [OrderStatus.PaymentPending],
        [OrderStatus.InventoryFailed] = [OrderStatus.Failed],
        [OrderStatus.PaymentPending] = [OrderStatus.PaymentApproved, OrderStatus.PaymentFailed],
        [OrderStatus.PaymentApproved] = [OrderStatus.ShippingPending],
        [OrderStatus.PaymentFailed] = [OrderStatus.Failed],
        [OrderStatus.ShippingPending] = [OrderStatus.ShippingCreated, OrderStatus.ShippingFailed],
        [OrderStatus.ShippingCreated] = [OrderStatus.Completed],
        [OrderStatus.ShippingFailed] = [OrderStatus.Failed],
        [OrderStatus.Completed] = [],
        [OrderStatus.Failed] = []
    };

    private Order()
    {
    }

    public Guid Id { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string? PaymentMethodToken { get; private set; }
    public string? CardLast4 { get; private set; }
    public Address ShippingAddress { get; private set; } = null!;
    public decimal TotalAmount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public OrderStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public string? InventoryReservationId { get; private set; }
    public string? PaymentReference { get; private set; }
    public string? ShipmentReference { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public List<OrderItem> Items { get; private set; } = [];
    public List<OrderStatusHistory> StatusHistory { get; private set; } = [];

    public static Order Create(
        Guid customerId,
        string customerName,
        string customerEmail,
        string? paymentMethodToken,
        string? cardLast4,
        Address shippingAddress,
        IEnumerable<OrderItem> items,
        string currency)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            CustomerId = customerId,
            CustomerName = customerName,
            CustomerEmail = customerEmail,
            PaymentMethodToken = paymentMethodToken,
            CardLast4 = cardLast4,
            ShippingAddress = shippingAddress,
            Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var item in items)
        {
            item.AssignOrder(order.Id);
            order.Items.Add(item);
        }

        order.TotalAmount = order.Items.Sum(x => x.LineTotal);
        order.Status = OrderStatus.Submitted;
        order.StatusHistory.Add(new OrderStatusHistory(order.Id, OrderStatus.Submitted, null, order.UpdatedAtUtc));

        return order;
    }

    public void MarkInventoryPending() => TransitionTo(OrderStatus.InventoryPending, null);

    public void RecordInventoryConfirmed(string reservationId)
    {
        InventoryReservationId = reservationId;
        TransitionTo(OrderStatus.InventoryConfirmed, null);
    }

    public void RecordInventoryFailed(string reason) => TransitionTo(OrderStatus.InventoryFailed, reason);

    public void MarkPaymentPending() => TransitionTo(OrderStatus.PaymentPending, null);

    public void RecordPaymentApproved(string paymentReference)
    {
        PaymentReference = paymentReference;
        TransitionTo(OrderStatus.PaymentApproved, null);
    }

    public void RecordPaymentFailed(string reason, string? paymentReference)
    {
        PaymentReference = paymentReference;
        TransitionTo(OrderStatus.PaymentFailed, reason);
    }

    public void MarkShippingPending() => TransitionTo(OrderStatus.ShippingPending, null);

    public void RecordShippingCreated(string shipmentReference)
    {
        ShipmentReference = shipmentReference;
        TransitionTo(OrderStatus.ShippingCreated, null);
    }

    public void RecordShippingFailed(string reason) => TransitionTo(OrderStatus.ShippingFailed, reason);

    public void MarkCompleted() => TransitionTo(OrderStatus.Completed, null);

    public void MarkFailed(string reason) => TransitionTo(OrderStatus.Failed, reason);

    private void TransitionTo(OrderStatus nextStatus, string? failureReason)
    {
        if (Status != default &&
            AllowedTransitions.TryGetValue(Status, out var validTransitions) &&
            !validTransitions.Contains(nextStatus))
        {
            throw new InvalidOperationException($"Invalid order transition from {Status} to {nextStatus}.");
        }

        Status = nextStatus;
        FailureReason = failureReason;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        StatusHistory.Add(new OrderStatusHistory(Id, nextStatus, failureReason, UpdatedAtUtc));
    }
}
