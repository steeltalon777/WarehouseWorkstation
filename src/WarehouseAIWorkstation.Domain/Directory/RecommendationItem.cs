namespace WarehouseAIWorkstation.Domain.Directory;

public sealed class RecommendationItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string ProblemType { get; set; } = string.Empty;

    public DirectoryEntityType EntityType { get; set; }

    public IReadOnlyList<string> CandidateEntityIds { get; set; } = Array.Empty<string>();

    public string Title { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public string Confidence { get; set; } = "medium";

    public string RecommendedAction { get; set; } = string.Empty;

    public IReadOnlyList<string> ManualActionsAvailable { get; set; } = Array.Empty<string>();

    public bool CanAddToBatch { get; set; } = true;

    public RecommendationStatus Status { get; set; } = RecommendationStatus.New;
}
