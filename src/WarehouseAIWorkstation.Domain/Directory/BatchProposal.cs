namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class BatchProposal
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public DirectoryEntityType EntityType { get; set; }

    public BatchActionType PlannedAction { get; set; }

    public IReadOnlyList<string> SelectedEntityIds { get; set; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, string?> FieldUpdates { get; set; } = new Dictionary<string, string?>();

    public IReadOnlyList<string> DraftRows { get; set; } = Array.Empty<string>();

    public IReadOnlyList<BatchPreviewRow> PreviewRows { get; set; } = Array.Empty<BatchPreviewRow>();

    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> ValidationIssues { get; set; } = Array.Empty<string>();

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string Source { get; set; } = "manual";
}
