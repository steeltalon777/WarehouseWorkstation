namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class DirectoryItem
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public string? Description { get; set; }

    public string? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string? UnitId { get; set; }

    public string? UnitName { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    public IReadOnlyList<string> AiFlags { get; set; } = Array.Empty<string>();
}
