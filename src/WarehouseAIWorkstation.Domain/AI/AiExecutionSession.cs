using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Execution Session — tracks the lifecycle of a single AI run,
/// including status, mode, budget, and artifact references. Stage 6 — FR-8.
/// </summary>
public sealed class AiExecutionSession
{
    /// <summary>
    /// Unique identifier for this execution session.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The chat session this execution belongs to.
    /// </summary>
    public Guid ChatSessionId { get; set; }

    /// <summary>
    /// The AI mode for this execution.
    /// </summary>
    public ChatMode Mode { get; set; }

    /// <summary>
    /// Current execution status.
    /// </summary>
    public AiExecutionStatus Status { get; set; } = AiExecutionStatus.Idle;

    /// <summary>
    /// Maximum number of steps allowed (budget).
    /// </summary>
    public int MaxSteps { get; set; }

    /// <summary>
    /// Maximum number of tool calls allowed (budget).
    /// </summary>
    public int MaxToolCalls { get; set; }

    /// <summary>
    /// Maximum execution duration in seconds (budget).
    /// </summary>
    public int MaxDurationSeconds { get; set; }

    /// <summary>
    /// Maximum token budget for this run.
    /// </summary>
    public int MaxTokens { get; set; }

    /// <summary>
    /// Number of steps executed so far.
    /// </summary>
    public int StepsExecuted { get; set; }

    /// <summary>
    /// Number of tool calls made so far.
    /// </summary>
    public int ToolCallsExecuted { get; set; }

    /// <summary>
    /// Number of tokens used so far.
    /// </summary>
    public int TokensUsed { get; set; }

    /// <summary>
    /// When the execution started.
    /// </summary>
    public DateTime? StartedAt { get; set; }

    /// <summary>
    /// When the execution completed or failed.
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Error message if the execution failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Username or identity of who triggered this execution.
    /// </summary>
    public string? ExecutedBy { get; set; }

    /// <summary>
    /// IDs of recommendations produced by this execution.
    /// </summary>
    public IReadOnlyList<Guid> RecommendationIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// IDs of request drafts produced by this execution.
    /// </summary>
    public IReadOnlyList<Guid> RequestDraftIds { get; set; } = Array.Empty<Guid>();

    /// <summary>
    /// Timestamp when this session was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when this session was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Returns the budget usage as a summary string.
    /// </summary>
    public string GetBudgetSummary()
    {
        return $"Steps: {StepsExecuted}/{MaxSteps}, " +
               $"Tool calls: {ToolCallsExecuted}/{MaxToolCalls}, " +
               $"Tokens: {TokensUsed}/{MaxTokens}";
    }

    /// <summary>
    /// Returns true if any budget limit has been reached.
    /// </summary>
    public bool IsBudgetExhausted()
    {
        return StepsExecuted >= MaxSteps ||
               ToolCallsExecuted >= MaxToolCalls ||
               TokensUsed >= MaxTokens;
    }
}
