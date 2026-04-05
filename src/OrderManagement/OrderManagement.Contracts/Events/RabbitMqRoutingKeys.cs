namespace OrderManagement.Contracts.Events;

public static class RabbitMqRoutingKeys
{
    public const string OrderSubmitted = "orders.submitted";
    public const string InventoryCheckRequested = "inventory.check.requested";
    public const string InventoryCheckCompleted = "inventory.check.completed";
    public const string InventoryConfirmed = "inventory.confirmed";
    public const string InventoryFailed = "inventory.failed";
    public const string PaymentProcessingRequested = "payment.processing.requested";
    public const string PaymentProcessed = "payment.processed";
    public const string PaymentApproved = "payment.approved";
    public const string PaymentRejected = "payment.rejected";
    public const string ShippingRequested = "shipping.requested";
    public const string ShippingCreated = "shipping.created";
    public const string ShippingFailed = "shipping.failed";
    public const string OrderCompleted = "orders.completed";
    public const string OrderFailed = "orders.failed";
}
