using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI tool log management — recording and reading persistent tool log entries.
/// Stage 6 — FR-6.
/// </summary>
public interface IAiToolLogService
{
    /// <summary>
    /// Records a tool call entry.
    /// </summary>
    Task<Result<Guid>> RecordAsync(AiToolLogEntry entry, CancellationToken ct = default);

    /// <summary>
    /// Gets a tool log entry by ID.
    /// </summary>
    Task<Result<AiToolLogEntry?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all tool log entries for a session.
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the most recent tool log entries.
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetRecentAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// Gets tool log entries filtered by date range.
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>
    /// Gets the total count of tool log entries.
    /// </summary>
    Task<Result<int>> GetTotalCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Purges old tool log entries.
    /// </summary>
    Task<Result<int>> PurgeOldEntriesAsync(DateTime cutoff, CancellationToken ct = default);
}
