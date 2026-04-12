using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of ISyncStateService.
/// Manages global and dataset-level sync states in persistent storage.
/// </summary>
public sealed class SyncStateService : ISyncStateService
{
    private readonly ISyncMetadataRepository _repository;
    private readonly ILogger _logger;

    public SyncStateService(ISyncMetadataRepository repository, ILogger logger)
    {
        _repository = repository;
        _logger = logger.ForContext<SyncStateService>();
    }

    public async Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default)
    {
        return await _repository.GetGlobalStateAsync(ct);
    }

    public async Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetStatesAsync(CancellationToken ct = default)
    {
        return await _repository.GetAllDatasetMetadataAsync(ct);
    }

    public async Task<DatasetSyncMetadata?> GetDatasetStateAsync(string datasetKey, CancellationToken ct = default)
    {
        return await _repository.GetDatasetMetadataAsync(datasetKey, ct);
    }

    public async Task SetDatasetStateAsync(string datasetKey, DatasetSyncState state, CancellationToken ct = default)
    {
        var metadata = await _repository.GetDatasetMetadataAsync(datasetKey, ct)
                       ?? new DatasetSyncMetadata { DatasetKey = datasetKey };

        metadata.State = state;
        metadata.LastAttemptAt = DateTimeOffset.UtcNow;

        if (state == DatasetSyncState.Current)
            metadata.LastSuccessAt = DateTimeOffset.UtcNow;
        else if (state == DatasetSyncState.Error)
            metadata.LastErrorAt = DateTimeOffset.UtcNow;

        await _repository.SaveDatasetMetadataAsync(metadata, ct);
        _logger.Debug("Dataset {DatasetKey} state changed to {State}.", datasetKey, state);
    }

    public async Task RecordDatasetAttemptAsync(string datasetKey, bool success, string? errorMessage = null, CancellationToken ct = default)
    {
        var metadata = await _repository.GetDatasetMetadataAsync(datasetKey, ct)
                       ?? new DatasetSyncMetadata { DatasetKey = datasetKey };

        metadata.LastAttemptAt = DateTimeOffset.UtcNow;

        if (success)
        {
            metadata.LastSuccessAt = DateTimeOffset.UtcNow;
            metadata.State = DatasetSyncState.Current;
            metadata.LastErrorMessage = null;
            metadata.LastErrorAt = null;
        }
        else
        {
            metadata.State = DatasetSyncState.Error;
            metadata.LastErrorAt = DateTimeOffset.UtcNow;
            metadata.LastErrorMessage = errorMessage;
        }

        await _repository.SaveDatasetMetadataAsync(metadata, ct);
        _logger.Debug("Dataset {DatasetKey} attempt recorded: success={Success}.", datasetKey, success);
    }

    public async Task UpdateDatasetWatermarkAsync(string datasetKey, string watermark, string? cursor = null, CancellationToken ct = default)
    {
        var metadata = await _repository.GetDatasetMetadataAsync(datasetKey, ct)
                       ?? new DatasetSyncMetadata { DatasetKey = datasetKey };

        metadata.ServerWatermark = watermark;
        metadata.ServerCursor = cursor;
        await _repository.SaveDatasetMetadataAsync(metadata, ct);
    }

    public async Task RecalculateGlobalStateAsync(CancellationToken ct = default)
    {
        var datasets = await _repository.GetAllDatasetMetadataAsync(ct);

        if (datasets.Count == 0)
        {
            await _repository.SetGlobalStateAsync(GlobalSyncState.NotBootstrapped, ct);
            return;
        }

        // Only consider datasets that have been attempted at least once
        var attemptedDatasets = datasets.Where(d => d.LastAttemptAt.HasValue).ToList();

        if (attemptedDatasets.Count == 0)
        {
            await _repository.SetGlobalStateAsync(GlobalSyncState.NotBootstrapped, ct);
            return;
        }

        var hasErrors = attemptedDatasets.Any(d => d.State == DatasetSyncState.Error);
        var hasStale = attemptedDatasets.Any(d => d.State == DatasetSyncState.Stale);
        var hasSyncing = attemptedDatasets.Any(d => d.State == DatasetSyncState.Syncing);

        if (hasSyncing)
        {
            await _repository.SetGlobalStateAsync(GlobalSyncState.Syncing, ct);
        }
        else if (hasErrors || hasStale)
        {
            await _repository.SetGlobalStateAsync(GlobalSyncState.Partial, ct);
        }
        else
        {
            await _repository.SetGlobalStateAsync(GlobalSyncState.Ready, ct);
        }

        var globalState = await _repository.GetGlobalStateAsync(ct);
        _logger.Information("Global sync state recalculated: {State}.", globalState);
    }

    public async Task InitializeDefaultDatasetsAsync(CancellationToken ct = default)
    {
        var defaultDatasets = new[]
        {
            DatasetKeys.Directories,
            DatasetKeys.Sites,
            DatasetKeys.Balances,
            DatasetKeys.OperationsHistory,
            DatasetKeys.AISessions,
            DatasetKeys.Recommendations,
            DatasetKeys.Attachments,
            DatasetKeys.RequestDrafts,
            DatasetKeys.ToolLog,
            DatasetKeys.LocalUsers
        };

        foreach (var key in defaultDatasets)
        {
            var existing = await _repository.GetDatasetMetadataAsync(key, ct);
            if (existing == null)
            {
                await _repository.SaveDatasetMetadataAsync(new DatasetSyncMetadata
                {
                    DatasetKey = key,
                    State = DatasetSyncState.NotSynced
                }, ct);
            }
        }
    }
}
