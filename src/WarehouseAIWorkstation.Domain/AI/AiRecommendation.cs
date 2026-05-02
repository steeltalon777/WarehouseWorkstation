using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Recommendation — persistent record of an AI-generated insight, problem identification,
/// or suggested action. Stage 6 — FR-5.
/// </summary>
public sealed class AiRecommendation
{
    /// <summary>
    /// Unique identifier for this recommendation.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The AI session that produced this recommendation.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// The AI mode in which this recommendation was generated.
    /// </summary>
    public ChatMode Mode { get; set; }

    /// <summary>
    /// Type of problem or domain area this recommendation addresses.
    /// </summary>
    public string ProblemType { get; set; } = string.Empty;

    /// <summary>
    /// Short title of the recommendation.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Summary of the recommendation content.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Reasoning behind the recommendation.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Confidence level: low, medium, high.
    /// High-confidence recommendations should have linked evidence.
    /// </summary>
    public string Confidence { get; set; } = "medium";

    /// <summary>
    /// Current status of the recommendation.
    /// </summary>
    public AiRecommendationStatus Status { get; set; } = AiRecommendationStatus.New;

    /// <summary>
    /// IDs of evidence records supporting this recommendation.
    /// </summary>
    public IReadOnlyList<Guid> EvidenceIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// IDs of related domain entities (directory items, documents, etc.).
    /// </summary>
    public IReadOnlyList<string> LinkedEntityIds { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Suggested next step for the user.
    /// </summary>
    public string SuggestedNextStep { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when this recommendation was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when this recommendation was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
