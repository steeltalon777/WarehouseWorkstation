namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiProviderCheckResult
{
    public bool IsAvailable { get; set; }

    public int? StatusCode { get; set; }

    public long LatencyMs { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? RawBody { get; set; }
}
