namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class BootstrapSyncResult
{
    public bool IsSuccess { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? RootUserIdentity { get; set; }

    /// <summary>
    /// Server time returned by the bootstrap sync endpoint.
    /// </summary>
    public DateTimeOffset? ServerTime { get; set; }

    /// <summary>
    /// Protocol version of the bootstrap contract.
    /// </summary>
    public int? ProtocolVersion { get; set; }

    /// <summary>
    /// Confirmed device context (device_id or similar identifier).
    /// </summary>
    public string? DeviceContext { get; set; }

    /// <summary>
    /// Raw server payload for future extensibility.
    /// </summary>
    public string? RawBody { get; set; }
}
