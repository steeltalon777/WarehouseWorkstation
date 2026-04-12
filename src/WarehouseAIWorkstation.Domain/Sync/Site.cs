namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Cached site from SyncServer.
/// </summary>
public sealed class Site
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Metadata { get; set; }
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
