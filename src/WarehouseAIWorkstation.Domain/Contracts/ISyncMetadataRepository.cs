using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for sync metadata (global state + per-dataset states).
/// </summary>
public interface ISyncMetadataRepository
{
    Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default);
    Task SetGlobalStateAsync(GlobalSyncState state, CancellationToken ct = default);
    Task<DatasetSyncMetadata?> GetDatasetMetadataAsync(string datasetKey, CancellationToken ct = default);
    Task SaveDatasetMetadataAsync(DatasetSyncMetadata metadata, CancellationToken ct = default);
    Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetMetadataAsync(CancellationToken ct = default);
}
