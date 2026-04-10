namespace WarehouseAIWorkstation.Domain.ToolResults;

public sealed class NormalizedUnitResult
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Symbol { get; set; }

    public bool IsActive { get; set; }
}
