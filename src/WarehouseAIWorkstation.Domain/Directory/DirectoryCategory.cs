namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class DirectoryCategory
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ParentId { get; set; }

    public string? ParentName { get; set; }

    public bool IsActive { get; set; } = true;

    public IReadOnlyList<string> AiFlags { get; set; } = Array.Empty<string>();
}
