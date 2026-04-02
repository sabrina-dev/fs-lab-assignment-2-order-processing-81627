namespace Inventory.Service.Messaging;

public static class RabbitMqTopology
{
    public const string CommandExchange = "order.workflow.commands";
    public const string EventExchange = "order.workflow.events";
    public const string DeadLetterExchange = "order.workflow.dlx";
    public const string OrderSubmittedQueue = "q.inventory.order.submitted";
    public const string OrderSubmittedDeadLetterQueue = "q.inventory.order.submitted.dlq";
    public const string OrderSubmittedDeadLetterRoutingKey = "orders.submitted.dlq";
}
