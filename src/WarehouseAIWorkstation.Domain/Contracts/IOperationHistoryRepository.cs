using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for operations history with retention policy support.
/// </summary>
public interface IOperationHistoryRepository
{
    Task<long> AddAsync(OperationHistoryEntry entry, CancellationToken ct = default);
    Task<OperationHistoryEntry?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<OperationHistoryEntry?> GetByOperationIdAsync(string operationId, CancellationToken ct = default);
    Task<IReadOnlyList<OperationHistoryEntry>> GetRecentAsync(int limit, CancellationToken ct = default);
    Task<IReadOnlyList<OperationHistoryEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
    Task<int> GetTotalCountAsync(CancellationToken ct = default);
}
