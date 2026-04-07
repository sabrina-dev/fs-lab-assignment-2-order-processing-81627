using System.Text.Json;

namespace Shipping.Service.Messaging;

public static class SerializerOptions
{
    public static readonly JsonSerializerOptions Instance = new(JsonSerializerDefaults.Web);
}
