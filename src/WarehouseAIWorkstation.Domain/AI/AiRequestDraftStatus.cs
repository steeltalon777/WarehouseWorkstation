namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// Request draft statuses as defined in Stage 6 — FR-10.
/// Tracks the lifecycle from draft creation through review and potential apply.
/// </summary>
public enum AiRequestDraftStatus
{
    /// <summary>
    /// Newly created draft, not yet reviewed.
    /// </summary>
    New,

    /// <summary>
    /// Draft is ready for user review.
    /// </summary>
    ReadyForReview,

    /// <summary>
    /// User approved the draft and it may proceed to apply (subject to approval guard).
    /// </summary>
    Approved,

    /// <summary>
    /// User rejected the draft.
    /// </summary>
    Rejected,

    /// <summary>
    /// Draft was successfully applied (mutate executed).
    /// </summary>
    Applied,

    /// <summary>
    /// Draft was cancelled by the user.
    /// </summary>
    Cancelled
}
