namespace OrderManagement.Contracts.Events;

public sealed record InventoryCheckItem
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

public sealed record ShippingAddressMessage
{
    public string Line1 { get; init; } = string.Empty;
    public string? Line2 { get; init; }
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string PostalCode { get; init; } = string.Empty;
    public string Country { get; init; } = string.Empty;
}

public sealed record ShipmentItemMessage
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

public sealed record OrderSubmittedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string? PaymentMethodToken { get; init; }
    public string? CardLast4 { get; init; }
    public ShippingAddressMessage ShippingAddress { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> ShipmentItems { get; init; } = Array.Empty<ShipmentItemMessage>();
    public IReadOnlyCollection<InventoryCheckItem> Items { get; init; } = Array.Empty<InventoryCheckItem>();
}

public sealed record InventoryCheckRequestedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string? PaymentMethodToken { get; init; }
    public string? CardLast4 { get; init; }
    public ShippingAddressMessage ShippingAddress { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> ShipmentItems { get; init; } = Array.Empty<ShipmentItemMessage>();
    public IReadOnlyCollection<InventoryCheckItem> Items { get; init; } = Array.Empty<InventoryCheckItem>();
}

public sealed record InventoryCheckCompletedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? ReservationId { get; init; }
    public string? Reason { get; init; }
}

public sealed record InventoryConfirmedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string ReservationId { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string? PaymentMethodToken { get; init; }
    public string? CardLast4 { get; init; }
    public ShippingAddressMessage ShippingAddress { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> ShipmentItems { get; init; } = Array.Empty<ShipmentItemMessage>();
}

public sealed record InventoryFailedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public sealed record PaymentProcessingRequestedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string ReservationId { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string? PaymentMethodToken { get; init; }
    public string? CardLast4 { get; init; }
    public ShippingAddressMessage ShippingAddress { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> ShipmentItems { get; init; } = Array.Empty<ShipmentItemMessage>();
}

public sealed record PaymentProcessedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string ReservationId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? PaymentReference { get; init; }
    public string? Reason { get; init; }
}

public sealed record PaymentApprovedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string ReservationId { get; init; } = string.Empty;
    public string PaymentReference { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public ShippingAddressMessage ShippingAddress { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> Items { get; init; } = Array.Empty<ShipmentItemMessage>();
}

public sealed record PaymentRejectedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string ReservationId { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string? PaymentReference { get; init; }
}

public sealed record ShippingRequestedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string? ReservationId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? PaymentReference { get; init; }
    public ShippingAddressMessage Address { get; init; } = new();
    public IReadOnlyCollection<ShipmentItemMessage> Items { get; init; } = Array.Empty<ShipmentItemMessage>();
}

public sealed record ShippingCreatedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string? ReservationId { get; init; }
    public string? PaymentReference { get; init; }
    public string ShipmentReference { get; init; } = string.Empty;
    public string TrackingNumber { get; init; } = string.Empty;
    public DateTimeOffset EstimatedDispatchAtUtc { get; init; }
}

public sealed record ShippingFailedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string? ReservationId { get; init; }
    public string? PaymentReference { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public sealed record OrderCompletedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
}

public sealed record OrderFailedIntegrationEvent : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
