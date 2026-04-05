namespace OrderManagement.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public const string CommandExchange = "order.workflow.commands";
    public const string EventExchange = "order.workflow.events";
    public const string DeadLetterExchange = "order.workflow.dlx";

    public const string InventoryCheckCompletedQueue = "q.order-management.inventory.check.completed";
    public const string PaymentProcessedQueue = "q.order-management.payment.processed";
    public const string ShippingCreatedQueue = "q.order-management.shipping.created";
    public const string ShippingFailedQueue = "q.order-management.shipping.failed";
}
