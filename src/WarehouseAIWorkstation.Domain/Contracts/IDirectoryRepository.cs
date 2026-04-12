using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for cached directory items from SyncServer.
/// </summary>
public interface IDirectoryRepository
{
    Task<bool> UpsertAsync(DirectoryItem item, CancellationToken ct = default);
    Task<DirectoryItem?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<DirectoryItem>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DirectoryItem>> GetByTypeAsync(string itemType, CancellationToken ct = default);
    Task<IReadOnlyList<DirectoryItem>> GetByParentIdAsync(string parentId, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int> PurgeAllAsync(CancellationToken ct = default);
    Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default);
    Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default);
}
