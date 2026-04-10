using System.Text.Json;

namespace WarehouseAIWorkstation.Infrastructure.Serialization;

public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
