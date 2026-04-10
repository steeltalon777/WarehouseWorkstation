namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CatalogItemResponse
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public string? CategoryName { get; set; }

    public string? UnitName { get; set; }

    public bool IsActive { get; set; }
}
