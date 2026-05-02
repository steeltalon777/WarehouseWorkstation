namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Evidence — persistent record of facts, references, and data points
/// that an AI recommendation or request draft is based on. Stage 6 — FR-4.
/// </summary>
public sealed class AiEvidence
{
    /// <summary>
    /// Unique identifier for this evidence record.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The AI session that produced this evidence.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Type of the source: local_file, internal_entity, text_snippet, document, tool_call_result.
    /// </summary>
    public string SourceType { get; set; } = string.Empty;

    /// <summary>
    /// Reference to the original source (file path, entity ID, tool call ID, etc.).
    /// </summary>
    public string SourceReference { get; set; } = string.Empty;

    /// <summary>
    /// Short title summarizing this evidence.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Brief content or excerpt from the source.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Why this evidence was used — the reasoning behind its relevance.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// ID of the recommendation this evidence supports (nullable if not yet linked).
    /// </summary>
    public Guid? RecommendationId { get; set; }

    /// <summary>
    /// ID of the request draft this evidence supports (nullable if not yet linked).
    /// </summary>
    public Guid? RequestDraftId { get; set; }

    /// <summary>
    /// Timestamp when this evidence was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
