namespace Inventory.Service.Domain;

public sealed class ProcessedMessage
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid OrderId { get; set; }
    public DateTimeOffset ProcessedAtUtc { get; set; }
}
