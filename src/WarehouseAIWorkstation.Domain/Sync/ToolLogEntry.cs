using WarehouseAIWorkstation.Domain.Tools;

namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent tool log entry.
/// </summary>
public sealed class ToolLogEntry
{
    public long Id { get; set; }
    public string InvocationId { get; set; } = string.Empty;
    public string ToolName { get; set; } = string.Empty;
    public ToolInvocationStatus Status { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public string? SourceEndpoint { get; set; }
    public long LatencyMs { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
}
