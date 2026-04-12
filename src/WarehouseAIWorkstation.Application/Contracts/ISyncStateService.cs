using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Service responsible for managing global and dataset-level sync states.
/// </summary>
public interface ISyncStateService
{
    Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetStatesAsync(CancellationToken ct = default);
    Task<DatasetSyncMetadata?> GetDatasetStateAsync(string datasetKey, CancellationToken ct = default);
    Task SetDatasetStateAsync(string datasetKey, DatasetSyncState state, CancellationToken ct = default);
    Task RecordDatasetAttemptAsync(string datasetKey, bool success, string? errorMessage = null, CancellationToken ct = default);
    Task UpdateDatasetWatermarkAsync(string datasetKey, string watermark, string? cursor = null, CancellationToken ct = default);
    Task RecalculateGlobalStateAsync(CancellationToken ct = default);
    Task InitializeDefaultDatasetsAsync(CancellationToken ct = default);
}
