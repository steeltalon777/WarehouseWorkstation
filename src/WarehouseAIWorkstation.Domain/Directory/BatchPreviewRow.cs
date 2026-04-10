namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class BatchPreviewRow
{
    public string EntityId { get; set; } = string.Empty;

    public string EntityLabel { get; set; } = string.Empty;

    public string PlannedChange { get; set; } = string.Empty;

    public string? Warning { get; set; }

    public string? ValidationIssue { get; set; }
}
