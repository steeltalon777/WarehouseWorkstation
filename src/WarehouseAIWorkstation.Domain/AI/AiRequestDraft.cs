using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Request Draft — structured draft of a user request or operation,
/// prepared by AI for subsequent review and explicit confirmation. Stage 6 — FR-10.
/// </summary>
public sealed class AiRequestDraft
{
    /// <summary>
    /// Unique identifier for this draft.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The AI session that produced this draft.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// The AI mode in which this draft was generated.
    /// </summary>
    public ChatMode Mode { get; set; }

    /// <summary>
    /// Short title of the draft.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Summary of the proposed action or request.
    /// </summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>
    /// Target domain or subsystem this draft applies to (e.g., directory, operation, balance).
    /// </summary>
    public string TargetDomain { get; set; } = string.Empty;

    /// <summary>
    /// Structured payload or intent description for the proposed action.
    /// </summary>
    public string ProposedPayload { get; set; } = string.Empty;

    /// <summary>
    /// Assumptions made by AI when creating this draft.
    /// </summary>
    public string Assumptions { get; set; } = string.Empty;

    /// <summary>
    /// Risks associated with applying this draft.
    /// </summary>
    public string Risks { get; set; } = string.Empty;

    /// <summary>
    /// IDs of evidence records supporting this draft.
    /// </summary>
    public IReadOnlyList<Guid> EvidenceIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// IDs of recommendations that were converted into this draft.
    /// </summary>
    public IReadOnlyList<Guid> RecommendationIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// Current status of the draft.
    /// </summary>
    public AiRequestDraftStatus Status { get; set; } = AiRequestDraftStatus.New;

    /// <summary>
    /// Timestamp when this draft was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when this draft was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
