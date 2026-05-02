namespace WarehouseAIWorkstation.Domain.Models;

/// <summary>
/// Metadata snapshot of a print operation.
/// </summary>
public sealed class PrintSnapshotMetadata
{
    public string Id { get; set; } = string.Empty;
    public string PrinterName { get; set; } = string.Empty;
    public int PageCount { get; set; }
    public DateTime PrintedAt { get; set; } = DateTime.UtcNow;
    public string? AdditionalInfo { get; set; }
}