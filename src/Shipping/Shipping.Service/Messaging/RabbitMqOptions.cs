namespace Shipping.Service.Messaging;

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
    public string PaymentApprovedQueue { get; set; } = RabbitMqTopology.PaymentApprovedQueue;
    public ushort PrefetchCount { get; set; } = 4;
}
