namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Cached balance entry from SyncServer.
/// </summary>
public sealed class Balance
{
    public string Id { get; set; } = string.Empty;
    public string ItemId { get; set; } = string.Empty;
    public string SiteId { get; set; } = string.Empty;
    public double Quantity { get; set; }
    public string? Unit { get; set; }
    public DateTime LastSyncedAt { get; set; } = DateTime.UtcNow;
}
