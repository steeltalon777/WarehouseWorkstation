namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent snapshot of the last successful bootstrap sync.
/// </summary>
public sealed class BootstrapSyncSnapshot
{
    public string ServerTime { get; set; } = string.Empty;
    public string ProtocolVersion { get; set; } = string.Empty;
    public string DeviceContext { get; set; } = string.Empty;
    public string? RootIdentitySummary { get; set; }
    public string? RawPayload { get; set; }
    public string? LastSyncTimestamp { get; set; }
    public string LastSyncStatus { get; set; } = "never";
}
