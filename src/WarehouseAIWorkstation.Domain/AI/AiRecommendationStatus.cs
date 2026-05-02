namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI recommendation statuses as defined in Stage 6 — FR-5.
/// Tracks the lifecycle from creation through review and potential conversion to request draft.
/// </summary>
public enum AiRecommendationStatus
{
    /// <summary>
    /// Newly created recommendation, not yet reviewed.
    /// </summary>
    New,

    /// <summary>
    /// User has reviewed the recommendation.
    /// </summary>
    Reviewed,

    /// <summary>
    /// User accepted the recommendation as valid.
    /// </summary>
    Accepted,

    /// <summary>
    /// User rejected the recommendation.
    /// </summary>
    Rejected,

    /// <summary>
    /// Recommendation was converted into a request draft.
    /// </summary>
    Drafted,

    /// <summary>
    /// Recommendation is no longer valid (expired or superseded).
    /// </summary>
    Expired
}
