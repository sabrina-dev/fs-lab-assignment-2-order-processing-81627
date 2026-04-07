namespace OrderManagement.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string CommandExchange { get; set; } = RabbitMqTopology.CommandExchange;
    public string EventExchange { get; set; } = RabbitMqTopology.EventExchange;
    public string DeadLetterExchange { get; set; } = RabbitMqTopology.DeadLetterExchange;
    public string InventoryCheckCompletedQueue { get; set; } = RabbitMqTopology.InventoryCheckCompletedQueue;
    public string PaymentProcessedQueue { get; set; } = RabbitMqTopology.PaymentProcessedQueue;
    public string ShippingCreatedQueue { get; set; } = RabbitMqTopology.ShippingCreatedQueue;
    public string ShippingFailedQueue { get; set; } = RabbitMqTopology.ShippingFailedQueue;
    public ushort PrefetchCount { get; set; } = 8;
}
