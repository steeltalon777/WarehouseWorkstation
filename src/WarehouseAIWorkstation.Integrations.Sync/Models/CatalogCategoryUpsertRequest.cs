namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CatalogCategoryUpsertRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Code { get; set; }

    public string? ParentId { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}