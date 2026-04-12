using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent tool log.
/// </summary>
public interface IToolLogRepository
{
    Task<long> AddEntryAsync(ToolLogEntry entry, CancellationToken ct = default);
    Task<ToolLogEntry?> GetEntryAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<ToolLogEntry>> GetRecentEntriesAsync(int limit, CancellationToken ct = default);
    Task<IReadOnlyList<ToolLogEntry>> GetEntriesByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
    Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
}
