namespace WarehouseAIWorkstation.Domain.ToolResults;

public sealed class NormalizedCategoryResult
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ParentName { get; set; }

    public bool IsActive { get; set; }
}
