namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Execution Budget Snapshot — captures budget usage at a point in time
/// during an execution session. Stage 6 — FR-12.
/// </summary>
public sealed class AiExecutionBudgetSnapshot
{
    /// <summary>
    /// Unique identifier for this snapshot.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The execution session this snapshot belongs to.
    /// </summary>
    public Guid ExecutionSessionId { get; set; }

    /// <summary>
    /// Steps executed at the time of this snapshot.
    /// </summary>
    public int StepsExecuted { get; set; }

    /// <summary>
    /// Tool calls executed at the time of this snapshot.
    /// </summary>
    public int ToolCallsExecuted { get; set; }

    /// <summary>
    /// Tokens used at the time of this snapshot.
    /// </summary>
    public int TokensUsed { get; set; }

    /// <summary>
    /// Elapsed time in seconds at the time of this snapshot.
    /// </summary>
    public double ElapsedSeconds { get; set; }

    /// <summary>
    /// Timestamp when this snapshot was taken.
    /// </summary>
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
}
