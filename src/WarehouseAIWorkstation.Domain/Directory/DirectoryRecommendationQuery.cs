namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class DirectoryRecommendationQuery
{
    public string UserGoal { get; set; } = "Проведи аудит справочника";

    public string? SearchHint { get; set; }

    public int? CategoryId { get; set; }

    public int MaxItemsToInspect { get; set; } = 50;

    public bool IncludeItems { get; set; } = true;

    public bool IncludeCategories { get; set; } = true;

    public bool IncludeUnits { get; set; } = true;
}
