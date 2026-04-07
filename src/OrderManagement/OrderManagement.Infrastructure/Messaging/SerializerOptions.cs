using System.Text.Json;

namespace OrderManagement.Infrastructure.Messaging;

public static class SerializerOptions
{
    public static readonly JsonSerializerOptions Instance = new(JsonSerializerDefaults.Web);
}
