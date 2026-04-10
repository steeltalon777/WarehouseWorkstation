namespace WarehouseAIWorkstation.Domain.ToolResults;

public sealed class NormalizedItemResult
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public string? CategoryName { get; set; }

    public string? UnitName { get; set; }

    public bool IsActive { get; set; }
}
