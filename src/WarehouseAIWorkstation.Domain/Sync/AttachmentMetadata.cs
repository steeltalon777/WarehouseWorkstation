namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent attachment metadata.
/// </summary>
public sealed class AttachmentMetadata
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string SessionId { get; set; } = string.Empty;
    public string LogicalId { get; set; } = string.Empty;
    public string? LocalPath { get; set; }
    public string? StorageKey { get; set; }
    public string? MimeType { get; set; }
    public long? Size { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
