using System.Text.Json.Serialization;

namespace WarehouseAIWorkstation.Integrations.Sync.Models;

/// <summary>
/// Response model for POST /api/v1/bootstrap/sync
/// </summary>
public sealed class BootstrapSyncResponse
{
    [JsonPropertyName("server_time")]
    public DateTimeOffset ServerTime { get; set; }

    [JsonPropertyName("protocol_version")]
    public int ProtocolVersion { get; set; }

    [JsonPropertyName("root_user")]
    public string? RootUser { get; set; }

    [JsonPropertyName("root_role")]
    public string? RootRole { get; set; }

    [JsonPropertyName("is_root")]
    public bool IsRoot { get; set; }

    [JsonPropertyName("device_id")]
    public string? DeviceId { get; set; }

    [JsonPropertyName("device_registered")]
    public bool DeviceRegistered { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("bootstrap_data")]
    public BootstrapDataPayload? BootstrapData { get; set; }
}

/// <summary>
/// Optional bootstrap data payload from server — reserved for future expansion.
/// </summary>
public sealed class BootstrapDataPayload
{
    [JsonPropertyName("sites")]
    public IReadOnlyList<string> SiteNames { get; set; } = Array.Empty<string>();

    [JsonPropertyName("catalog_version")]
    public long? CatalogVersion { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}
