namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Diagnostics Snapshot — captures the current state of the AI subsystem
/// for diagnostics display. Stage 6 — FR-7.
/// </summary>
public sealed class AiDiagnosticsSnapshot
{
    /// <summary>
    /// Unique identifier for this diagnostics snapshot.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Whether AI is globally enabled.
    /// </summary>
    public bool IsGloballyEnabled { get; set; }

    /// <summary>
    /// Selected AI provider name (e.g., "OpenAI", "Local Qwen").
    /// </summary>
    public string ProviderName { get; set; } = string.Empty;

    /// <summary>
    /// Selected model name.
    /// </summary>
    public string ModelName { get; set; } = string.Empty;

    /// <summary>
    /// Configured budget limits.
    /// </summary>
    public string BudgetConfig { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp of the last successful run.
    /// </summary>
    public DateTime? LastSuccessfulRunAt { get; set; }

    /// <summary>
    /// Timestamp of the last error.
    /// </summary>
    public DateTime? LastErrorAt { get; set; }

    /// <summary>
    /// Last error message.
    /// </summary>
    public string? LastErrorMessage { get; set; }

    /// <summary>
    /// Number of cancelled runs.
    /// </summary>
    public int CancelledRunsCount { get; set; }

    /// <summary>
    /// Number of guard-blocked attempts.
    /// </summary>
    public int GuardBlockedCount { get; set; }

    /// <summary>
    /// Number of attachment loading errors.
    /// </summary>
    public int AttachmentErrorsCount { get; set; }

    /// <summary>
    /// Number of tool execution errors.
    /// </summary>
    public int ToolExecutionErrorsCount { get; set; }

    /// <summary>
    /// Current health/availability state of the AI subsystem.
    /// Values: healthy, degraded, unavailable.
    /// </summary>
    public string HealthState { get; set; } = "unknown";

    /// <summary>
    /// Timestamp when this snapshot was taken.
    /// </summary>
    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;
}
