namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class RecommendationSet
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public string Summary { get; set; } = string.Empty;

    public IReadOnlyList<RecommendationItem> Items { get; set; } = Array.Empty<RecommendationItem>();
}
