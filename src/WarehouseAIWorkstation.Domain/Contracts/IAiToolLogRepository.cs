using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI tool log entries. Stage 6 — FR-6.
/// </summary>
public interface IAiToolLogRepository
{
    /// <summary>
    /// Adds a new tool log entry.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiToolLogEntry entry, CancellationToken ct = default);

    /// <summary>
    /// Gets a single tool log entry by ID.
    /// </summary>
    Task<Result<AiToolLogEntry?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all tool log entries for a specific AI session.
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the most recent tool log entries (limited by count).
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetRecentEntriesAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// Gets tool log entries filtered by date range.
    /// </summary>
    Task<Result<IReadOnlyList<AiToolLogEntry>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);

    /// <summary>
    /// Gets the total count of tool log entries.
    /// </summary>
    Task<Result<int>> GetTotalCountAsync(CancellationToken ct = default);

    /// <summary>
    /// Purges tool log entries older than the specified date.
    /// </summary>
    Task<Result<int>> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
}
