using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for cached sites from SyncServer.
/// </summary>
public interface ISiteRepository
{
    Task<bool> UpsertAsync(Site site, CancellationToken ct = default);
    Task<Site?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Site>> GetAllAsync(CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int> PurgeAllAsync(CancellationToken ct = default);
    Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default);
    Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default);
}
