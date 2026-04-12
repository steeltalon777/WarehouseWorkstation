namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent recommendation entry.
/// </summary>
public sealed class Recommendation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Content { get; set; } = string.Empty;
    public string? Status { get; set; }
    public string? Source { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ItemId { get; set; }
    public string? CategoryId { get; set; }
    public string? OperationContext { get; set; }
}
