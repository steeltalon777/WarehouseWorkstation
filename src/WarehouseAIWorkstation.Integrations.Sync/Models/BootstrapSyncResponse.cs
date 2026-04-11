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
    public string? ProtocolVersionStr { get; set; }

    /// <summary>
    /// Parsed protocol version number.
    /// </summary>
    [JsonIgnore]
    public int ProtocolVersion
    {
        get
        {
            if (int.TryParse(ProtocolVersionStr?.Split('.')[0], out var v))
                return v;
            return 1;
        }
    }

    [JsonPropertyName("root_user")]
    public BootstrapRootUser? RootUser { get; set; }

    [JsonPropertyName("root_role")]
    public string? RootRole { get; set; }

    [JsonPropertyName("is_root")]
    public bool IsRoot { get; set; }

    [JsonPropertyName("device_id")]
    public int DeviceId { get; set; }

    [JsonPropertyName("device_registered")]
    public bool DeviceRegistered { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("bootstrap_data")]
    public BootstrapDataPayload? BootstrapData { get; set; }
}

public sealed class BootstrapRootUser
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("full_name")]
    public string? FullName { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }

    [JsonPropertyName("is_root")]
    public bool IsRoot { get; set; }

    [JsonPropertyName("role")]
    public string? Role { get; set; }
}

/// <summary>
/// Bootstrap data payload from server.
/// </summary>
public sealed class BootstrapDataPayload
{
    [JsonPropertyName("available_sites")]
    public IReadOnlyList<BootstrapSiteInfo> AvailableSites { get; set; } = Array.Empty<BootstrapSiteInfo>();

    [JsonPropertyName("protocol_version")]
    public string? ProtocolVersion { get; set; }

    [JsonPropertyName("settings")]
    public BootstrapSettingsPayload? Settings { get; set; }
}

public sealed class BootstrapSiteInfo
{
    [JsonPropertyName("site_id")]
    public int SiteId { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("is_active")]
    public bool IsActive { get; set; }
}

public sealed class BootstrapSettingsPayload
{
    [JsonPropertyName("max_tool_calls_per_request")]
    public int? MaxToolCallsPerRequest { get; set; }

    [JsonPropertyName("max_pages_to_read")]
    public int? MaxPagesToRead { get; set; }

    [JsonPropertyName("default_context_window_tokens")]
    public int? DefaultContextWindowTokens { get; set; }
}
