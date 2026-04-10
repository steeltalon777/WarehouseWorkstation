namespace WarehouseAIWorkstation.Domain.AuditResults;

public sealed class DirectoryAuditResult
{
    public string Summary { get; set; } = string.Empty;

    public IReadOnlyList<DirectoryAuditFinding> Findings { get; set; } = Array.Empty<DirectoryAuditFinding>();

    public IReadOnlyList<string> RecommendedNextActions { get; set; } = Array.Empty<string>();

    public IReadOnlyList<string> UsedTools { get; set; } = Array.Empty<string>();

    public int InspectedItemsCount { get; set; }

    public int InspectedCategoriesCount { get; set; }

    public int InspectedUnitsCount { get; set; }
}
