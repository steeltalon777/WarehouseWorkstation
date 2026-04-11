namespace WarehouseAIWorkstation.Domain.Storage;

/// <summary>
/// Information about a single migration that has been applied.
/// </summary>
public sealed class MigrationInfo
{
    public int Id { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public bool Success => string.IsNullOrEmpty(ErrorMessage);
}
