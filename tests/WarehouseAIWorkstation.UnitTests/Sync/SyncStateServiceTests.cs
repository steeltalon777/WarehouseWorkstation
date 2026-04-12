using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Sync;

public class SyncStateServiceTests
{
    private readonly InMemorySyncMetadataRepository _repo;
    private readonly SyncStateService _service;

    public SyncStateServiceTests()
    {
        _repo = new InMemorySyncMetadataRepository();
        _service = new SyncStateService(_repo, Serilog.Log.ForContext<SyncStateService>());
    }

    [Fact]
    public async Task GetGlobalStateAsync_ReturnsNotBootstrapped_WhenNoData()
    {
        var state = await _service.GetGlobalStateAsync();
        Assert.Equal(GlobalSyncState.NotBootstrapped, state);
    }

    [Fact]
    public async Task SetDatasetStateAsync_UpdatesState()
    {
        await _service.SetDatasetStateAsync(DatasetKeys.Directories, DatasetSyncState.Syncing);
        var metadata = await _service.GetDatasetStateAsync(DatasetKeys.Directories);

        Assert.NotNull(metadata);
        Assert.Equal(DatasetSyncState.Syncing, metadata!.State);
    }

    [Fact]
    public async Task RecordDatasetAttemptAsync_SetsSuccessState()
    {
        await _service.RecordDatasetAttemptAsync(DatasetKeys.Directories, success: true);
        var metadata = await _service.GetDatasetStateAsync(DatasetKeys.Directories);

        Assert.NotNull(metadata);
        Assert.Equal(DatasetSyncState.Current, metadata!.State);
        Assert.NotNull(metadata.LastSuccessAt);
        Assert.Null(metadata.LastErrorMessage);
    }

    [Fact]
    public async Task RecordDatasetAttemptAsync_SetsErrorState()
    {
        await _service.RecordDatasetAttemptAsync(DatasetKeys.Directories, success: false, errorMessage: "Connection refused");
        var metadata = await _service.GetDatasetStateAsync(DatasetKeys.Directories);

        Assert.NotNull(metadata);
        Assert.Equal(DatasetSyncState.Error, metadata!.State);
        Assert.Equal("Connection refused", metadata.LastErrorMessage);
        Assert.NotNull(metadata.LastErrorAt);
    }

    [Fact]
    public async Task RecalculateGlobalStateAsync_AllCurrent_SetsReady()
    {
        await _service.InitializeDefaultDatasetsAsync();

        foreach (var key in new[] { DatasetKeys.Directories, DatasetKeys.Sites, DatasetKeys.Balances })
        {
            await _service.RecordDatasetAttemptAsync(key, success: true);
        }

        await _service.RecalculateGlobalStateAsync();
        var globalState = await _service.GetGlobalStateAsync();

        Assert.Equal(GlobalSyncState.Ready, globalState);
    }

    [Fact]
    public async Task RecalculateGlobalStateAsync_PartialError_SetsPartial()
    {
        await _service.InitializeDefaultDatasetsAsync();
        await _service.RecordDatasetAttemptAsync(DatasetKeys.Directories, success: true);
        await _service.RecordDatasetAttemptAsync(DatasetKeys.Sites, success: false, errorMessage: "Timeout");
        await _service.RecordDatasetAttemptAsync(DatasetKeys.Balances, success: true);

        await _service.RecalculateGlobalStateAsync();
        var globalState = await _service.GetGlobalStateAsync();

        Assert.Equal(GlobalSyncState.Partial, globalState);
    }

    [Fact]
    public async Task InitializeDefaultDatasetsAsync_CreatesAllKeys()
    {
        await _service.InitializeDefaultDatasetsAsync();
        var datasets = await _service.GetAllDatasetStatesAsync();

        Assert.Equal(10, datasets.Count);
        Assert.Contains(datasets, d => d.DatasetKey == DatasetKeys.Directories);
        Assert.Contains(datasets, d => d.DatasetKey == DatasetKeys.Sites);
        Assert.Contains(datasets, d => d.DatasetKey == DatasetKeys.Balances);
        Assert.Contains(datasets, d => d.DatasetKey == DatasetKeys.AISessions);
        Assert.Contains(datasets, d => d.DatasetKey == DatasetKeys.ToolLog);
    }

    [Fact]
    public async Task UpdateDatasetWatermarkAsync_UpdatesWatermark()
    {
        await _service.UpdateDatasetWatermarkAsync(DatasetKeys.Directories, "2026-04-12T10:00:00Z", "cursor-123");
        var metadata = await _service.GetDatasetStateAsync(DatasetKeys.Directories);

        Assert.NotNull(metadata);
        Assert.Equal("2026-04-12T10:00:00Z", metadata!.ServerWatermark);
        Assert.Equal("cursor-123", metadata.ServerCursor);
    }
}

/// <summary>
/// In-memory implementation of ISyncMetadataRepository for testing.
/// </summary>
public sealed class InMemorySyncMetadataRepository : ISyncMetadataRepository
{
    private GlobalSyncState _globalState = GlobalSyncState.NotBootstrapped;
    private readonly Dictionary<string, DatasetSyncMetadata> _datasets = new();

    public Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default) =>
        Task.FromResult(_globalState);

    public Task SetGlobalStateAsync(GlobalSyncState state, CancellationToken ct = default)
    {
        _globalState = state;
        return Task.CompletedTask;
    }

    public Task<DatasetSyncMetadata?> GetDatasetMetadataAsync(string datasetKey, CancellationToken ct = default) =>
        Task.FromResult(_datasets.TryGetValue(datasetKey, out var meta) ? meta : null);

    public Task SaveDatasetMetadataAsync(DatasetSyncMetadata metadata, CancellationToken ct = default)
    {
        _datasets[metadata.DatasetKey] = metadata;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetMetadataAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DatasetSyncMetadata>>(_datasets.Values.ToList());
}
