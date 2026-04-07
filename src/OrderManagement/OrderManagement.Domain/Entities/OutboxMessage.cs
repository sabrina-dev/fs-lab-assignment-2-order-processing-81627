using System.Text.Json;

namespace OrderManagement.Domain.Entities;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string RoutingKey { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredOnUtc { get; private set; }
    public DateTimeOffset? ProcessedOnUtc { get; private set; }
    public string? Error { get; private set; }

    public static OutboxMessage Create<TMessage>(TMessage message, string routingKey)
    {
        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = typeof(TMessage).Name,
            RoutingKey = routingKey,
            Payload = JsonSerializer.Serialize(message),
            OccurredOnUtc = DateTimeOffset.UtcNow
        };
    }

    public void MarkProcessed()
    {
        ProcessedOnUtc = DateTimeOffset.UtcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Error = error;
    }
}
