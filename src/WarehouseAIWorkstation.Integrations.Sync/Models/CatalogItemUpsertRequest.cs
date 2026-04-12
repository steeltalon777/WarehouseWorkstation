namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class CatalogItemUpsertRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public string? CategoryId { get; set; }

    public string? UnitId { get; set; }

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}