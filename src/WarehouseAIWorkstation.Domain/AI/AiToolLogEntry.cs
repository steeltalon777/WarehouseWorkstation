namespace WarehouseAIWorkstation.Domain.AI;

/// <summary>
/// AI Tool Log Entry — persistent record of a single tool call made during an AI run.
/// Stage 6 — FR-6.
/// </summary>
public sealed class AiToolLogEntry
{
    /// <summary>
    /// Unique identifier for this log entry.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// The AI session that made this tool call.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Sequential step number within the execution session.
    /// </summary>
    public int StepNumber { get; set; }

    /// <summary>
    /// Name of the tool that was called.
    /// </summary>
    public string ToolName { get; set; } = string.Empty;

    /// <summary>
    /// Intent or purpose of the tool call.
    /// </summary>
    public string ToolIntent { get; set; } = string.Empty;

    /// <summary>
    /// Summary of the input provided to the tool.
    /// </summary>
    public string InputSummary { get; set; } = string.Empty;

    /// <summary>
    /// Summary of the tool's result.
    /// </summary>
    public string ResultSummary { get; set; } = string.Empty;

    /// <summary>
    /// When the tool call started.
    /// </summary>
    public DateTime StartTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the tool call completed.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Status of the tool call: success, failed, cancelled, timeout.
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Error text if the tool call failed.
    /// </summary>
    public string? ErrorText { get; set; }

    /// <summary>
    /// Timestamp when this log entry was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
