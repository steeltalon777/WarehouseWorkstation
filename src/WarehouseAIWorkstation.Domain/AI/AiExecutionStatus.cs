namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// Execution session statuses as defined in Stage 6 — FR-8.
/// Tracks the lifecycle of an AI run from creation through completion or cancellation.
/// </summary>
public enum AiExecutionStatus
{
    /// <summary>
    /// Session created but not yet started.
    /// </summary>
    Idle,

    /// <summary>
    /// Session is queued for execution.
    /// </summary>
    Queued,

    /// <summary>
    /// Session is actively running.
    /// </summary>
    Running,

    /// <summary>
    /// Session completed successfully.
    /// </summary>
    Completed,

    /// <summary>
    /// Session failed due to an error.
    /// </summary>
    Failed,

    /// <summary>
    /// Session was cancelled by the system or programmatically.
    /// </summary>
    Cancelled,

    /// <summary>
    /// Session was explicitly stopped by the user via STOP button.
    /// </summary>
    StoppedByUser,

    /// <summary>
    /// Session requires user approval before proceeding (approval guard triggered).
    /// </summary>
    ApprovalRequired,

    /// <summary>
    /// Session stopped due to budget exhaustion.
    /// </summary>
    BudgetExhausted
}
