using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for cached balances from SyncServer.
/// </summary>
public interface IBalanceRepository
{
    Task<bool> UpsertAsync(Balance balance, CancellationToken ct = default);
    Task<Balance?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Balance>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Balance>> GetByItemIdAsync(string itemId, CancellationToken ct = default);
    Task<IReadOnlyList<Balance>> GetBySiteIdAsync(string siteId, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int> PurgeAllAsync(CancellationToken ct = default);
    Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default);
    Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default);
}
