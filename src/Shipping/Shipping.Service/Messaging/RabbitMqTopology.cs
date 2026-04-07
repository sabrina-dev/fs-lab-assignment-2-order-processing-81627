namespace Shipping.Service.Messaging;

public static class RabbitMqTopology
{
    public const string CommandExchange = "order.workflow.commands";
    public const string EventExchange = "order.workflow.events";
    public const string DeadLetterExchange = "order.workflow.dlx";
    public const string PaymentApprovedQueue = "q.shipping.payment.approved";
    public const string PaymentApprovedDeadLetterQueue = "q.shipping.payment.approved.dlq";
    public const string PaymentApprovedDeadLetterRoutingKey = "payment.approved.dlq";
}
