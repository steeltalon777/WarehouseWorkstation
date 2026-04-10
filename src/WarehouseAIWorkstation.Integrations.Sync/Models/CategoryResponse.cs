namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CategoryResponse
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ParentName { get; set; }

    public bool IsActive { get; set; }
}
