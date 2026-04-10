namespace WarehouseAIWorkstation.Domain.Audit;

public sealed class DirectoryAuditRequest
{
    public Guid SessionId { get; set; }

    public string UserGoal { get; set; } = string.Empty;

    public string? SearchHint { get; set; }

    public int? CategoryId { get; set; }

    public int MaxItemsToInspect { get; set; } = 50;

    public bool IncludeUnits { get; set; } = true;

    public bool IncludeCategories { get; set; } = true;

    public bool IncludeItems { get; set; } = true;
}
