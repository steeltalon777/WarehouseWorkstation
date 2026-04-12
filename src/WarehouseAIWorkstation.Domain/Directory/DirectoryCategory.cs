namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class DirectoryCategory
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Code { get; set; }

    public string? ParentId { get; set; }

    public string? ParentName { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    public IReadOnlyList<string> AiFlags { get; set; } = Array.Empty<string>();
}
