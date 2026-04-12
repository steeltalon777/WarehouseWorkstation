namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent operation history entry.
/// </summary>
public sealed class OperationHistoryEntry
{
    public long Id { get; set; }
    public string OperationId { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Payload { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
    public string? ExecutedBy { get; set; }
}
