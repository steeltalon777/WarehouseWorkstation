namespace WarehouseAIWorkstation.Integrations.Sync.Models;

/// <summary>
/// Результат проверки Device Token через POST /ping.
/// </summary>
public sealed class DeviceTokenValidationResult
{
    public bool IsValid { get; set; }

    public int? StatusCode { get; set; }

    public long LatencyMs { get; set; }

    public string Message { get; set; } = string.Empty;

    public string? ErrorCode { get; set; }

    public string? RawBody { get; set; }
}
