namespace WarehouseAIWorkstation.Domain.Sync;

/// <summary>
/// Persistent request draft.
/// </summary>
public sealed class RequestDraft
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string? Scope { get; set; }
    public string? Owner { get; set; }
    public string? PageContext { get; set; }
    public string TextPayload { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? AttachmentReferences { get; set; }
    public string? SessionReferences { get; set; }
}
