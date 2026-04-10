namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class SyncAuthIdentityResult
{
    public bool IsAuthorized { get; set; }

    public int? StatusCode { get; set; }

    public long LatencyMs { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? Username { get; set; }

    public string? Role { get; set; }

    public bool? IsRoot { get; set; }

    public string? AllowedTools { get; set; }

    public string? RawBody { get; set; }
}
