using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI execution session lifecycle management. Stage 6 — FR-8, FR-12, FR-13.
/// Controls the full lifecycle: Run, Stop, Cancel, Retry, budget tracking.
/// </summary>
public interface IAiExecutionControlService
{
    /// <summary>
    /// Creates a new execution session and starts it (Run).
    /// Returns the execution session ID.
    /// </summary>
    Task<Result<Guid>> StartAsync(Guid chatSessionId, ChatMode mode, AiExecutionBudget budget, CancellationToken ct = default);

    /// <summary>
    /// Stops the currently running execution session (Stop by user).
    /// </summary>
    Task<Result<bool>> StopAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Cancels a queued or running execution session.
    /// </summary>
    Task<Result<bool>> CancelAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Retries a failed or cancelled execution session.
    /// </summary>
    Task<Result<Guid>> RetryAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Marks the execution session as completed.
    /// </summary>
    Task<Result<bool>> CompleteAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Marks the execution session as failed with an error message.
    /// </summary>
    Task<Result<bool>> FailAsync(Guid executionSessionId, string errorMessage, CancellationToken ct = default);

    /// <summary>
    /// Records a step execution and updates budget counters.
    /// </summary>
    Task<Result<bool>> RecordStepAsync(Guid executionSessionId, int tokensUsed, CancellationToken ct = default);

    /// <summary>
    /// Records a tool call execution and updates budget counters.
    /// </summary>
    Task<Result<bool>> RecordToolCallAsync(Guid executionSessionId, int tokensUsed, CancellationToken ct = default);

    /// <summary>
    /// Gets the current execution session by ID.
    /// </summary>
    Task<Result<AiExecutionSession?>> GetSessionAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets all execution sessions for a chat session.
    /// </summary>
    Task<Result<IReadOnlyList<AiExecutionSession>>> GetSessionsAsync(Guid chatSessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the currently running (or queued) execution session for a chat session, if any.
    /// </summary>
    Task<Result<AiExecutionSession?>> GetActiveSessionAsync(Guid chatSessionId, CancellationToken ct = default);

    /// <summary>
    /// Checks if the execution session has exhausted any budget limit.
    /// Returns true if budget is exhausted.
    /// </summary>
    Task<Result<bool>> IsBudgetExhaustedAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Captures a budget snapshot for the current execution state.
    /// </summary>
    Task<Result<Guid>> CaptureBudgetSnapshotAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the latest budget snapshot for an execution session.
    /// </summary>
    Task<Result<AiExecutionBudgetSnapshot?>> GetLatestBudgetSnapshotAsync(Guid executionSessionId, CancellationToken ct = default);
}

/// <summary>
/// Execution budget configuration for a new AI run.
/// </summary>
public sealed class AiExecutionBudget
{
    /// <summary>
    /// Maximum number of steps allowed. Default: 10.
    /// </summary>
    public int MaxSteps { get; set; } = 10;

    /// <summary>
    /// Maximum number of tool calls allowed. Default: 50.
    /// </summary>
    public int MaxToolCalls { get; set; } = 50;

    /// <summary>
    /// Maximum execution duration in seconds. Default: 300 (5 minutes).
    /// </summary>
    public int MaxDurationSeconds { get; set; } = 300;

    /// <summary>
    /// Maximum token budget. Default: 8000.
    /// </summary>
    public int MaxTokens { get; set; } = 8000;

    /// <summary>
    /// Creates a default budget for quick analysis runs.
    /// </summary>
    public static AiExecutionBudget Quick => new()
    {
        MaxSteps = 5,
        MaxToolCalls = 10,
        MaxDurationSeconds = 120,
        MaxTokens = 4000
    };

    /// <summary>
    /// Creates a default budget for full analysis runs.
    /// </summary>
    public static AiExecutionBudget Full => new()
    {
        MaxSteps = 20,
        MaxToolCalls = 100,
        MaxDurationSeconds = 600,
        MaxTokens = 16000
    };
}
