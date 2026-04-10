namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class SyncCheckResult
{
    public bool IsAvailable { get; set; }

    public int? StatusCode { get; set; }

    public long LatencyMs { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? RawBody { get; set; }
}
