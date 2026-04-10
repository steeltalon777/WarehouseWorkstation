namespace WarehouseAIWorkstation.Domain.ToolResults;

public sealed class NormalizedSiteResult
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
