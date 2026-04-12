namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CatalogItemResponse
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public string? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string? UnitId { get; set; }

    public string? UnitName { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }
}