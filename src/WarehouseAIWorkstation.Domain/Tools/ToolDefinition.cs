namespace WarehouseAIWorkstation.Domain.Tools;

public sealed class ToolDefinition
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool ReadOnly { get; set; }

    public IReadOnlyList<string> InputFields { get; set; } = Array.Empty<string>();
}
