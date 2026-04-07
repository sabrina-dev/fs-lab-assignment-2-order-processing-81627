namespace OrderManagement.Domain.Entities;

public sealed class InboxMessage
{
    private InboxMessage()
    {
    }

    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public DateTimeOffset ProcessedOnUtc { get; private set; }

    public static InboxMessage Create(Guid eventId, string eventType)
    {
        return new InboxMessage
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            EventType = eventType,
            ProcessedOnUtc = DateTimeOffset.UtcNow
        };
    }
}
