using System.Text.Json;

namespace OrderManagement.Contracts.Events;

public sealed record IntegrationEventLogContext(string? OrderId, string? CustomerId, string? CorrelationId)
{
    public static IntegrationEventLogContext FromJson(string payload)
    {
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;

            return new IntegrationEventLogContext(
                ReadProperty(root, "OrderId"),
                ReadProperty(root, "CustomerId"),
                ReadProperty(root, "CorrelationId"));
        }
        catch (JsonException)
        {
            return new IntegrationEventLogContext(null, null, null);
        }
    }

    private static string? ReadProperty(JsonElement element, string propertyName)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.Null => null,
                    _ => property.Value.GetRawText()
                };
            }
        }

        return null;
    }
}
