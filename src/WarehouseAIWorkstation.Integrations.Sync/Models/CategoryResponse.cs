namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CategoryResponse
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Code { get; set; }

    public string? ParentId { get; set; }

    public string? ParentName { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }
}