namespace Payment.Service.Messaging;

public static class RabbitMqTopology
{
    public const string CommandExchange = "order.workflow.commands";
    public const string EventExchange = "order.workflow.events";
    public const string DeadLetterExchange = "order.workflow.dlx";
    public const string InventoryConfirmedQueue = "q.payment.inventory.confirmed";
    public const string InventoryConfirmedDeadLetterQueue = "q.payment.inventory.confirmed.dlq";
    public const string InventoryConfirmedDeadLetterRoutingKey = "inventory.confirmed.dlq";
}
