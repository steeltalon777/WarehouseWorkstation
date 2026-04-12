namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Cached directory item from SyncServer.
/// </summary>
public sealed class DirectoryItem
{
    public string Id { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty; // "category", "item", "unit", etc.
    public string? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Metadata { get; set; } // JSON blob for additional data
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
