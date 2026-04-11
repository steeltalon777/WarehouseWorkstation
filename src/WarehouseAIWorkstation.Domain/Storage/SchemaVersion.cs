namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Represents the current schema version of the local storage.
/// </summary>
public sealed class SchemaVersion
{
    public int Version { get; set; }
    public DateTime AppliedAt { get; set; }
    public string Description { get; set; } = string.Empty;
}
