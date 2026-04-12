using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IRefreshOrchestrator.
/// Manages dataset refresh operations with support for partial failures.
/// </summary>
public sealed class RefreshOrchestrator : IRefreshOrchestrator
{
    private readonly ISyncStateService _syncStateService;
    private readonly IDirectoryRepository _directoryRepo;
    private readonly ISiteRepository _siteRepo;
    private readonly IBalanceRepository _balanceRepo;
    private readonly IToolLogRepository _toolLogRepo;
    private readonly IRecommendationRepository _recommendationRepo;
    private readonly IRequestDraftRepository _draftRepo;
    private readonly IOperationHistoryRepository _historyRepo;
    private readonly IAttachmentMetadataRepository _attachmentRepo;
    private readonly IChatSessionStore _chatStore;
    private readonly IDirectoryWorkspaceSyncService _directoryWorkspaceSyncService;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public RefreshOrchestrator(
        ISyncStateService syncStateService,
        IDirectoryRepository directoryRepo,
        ISiteRepository siteRepo,
        IBalanceRepository balanceRepo,
        IToolLogRepository toolLogRepo,
        IRecommendationRepository recommendationRepo,
        IRequestDraftRepository draftRepo,
        IOperationHistoryRepository historyRepo,
        IAttachmentMetadataRepository attachmentRepo,
        IChatSessionStore chatStore,
        IDirectoryWorkspaceSyncService directoryWorkspaceSyncService,
        ILogger logger)
    {
        _syncStateService = syncStateService;
        _directoryRepo = directoryRepo;
        _siteRepo = siteRepo;
        _balanceRepo = balanceRepo;
        _toolLogRepo = toolLogRepo;
        _recommendationRepo = recommendationRepo;
        _draftRepo = draftRepo;
        _historyRepo = historyRepo;
        _attachmentRepo = attachmentRepo;
        _chatStore = chatStore;
        _directoryWorkspaceSyncService = directoryWorkspaceSyncService;
        _logger = logger.ForContext<RefreshOrchestrator>();
    }

    public async Task<RefreshResult> RefreshAllAsync(CancellationToken ct = default)
    {
        if (!await _refreshLock.WaitAsync(0, ct))
        {
            _logger.Warning("Refresh already in progress.");
            return RefreshResult.Failure;
        }

        try
        {
            await _syncStateService.SetDatasetStateAsync(DatasetKeys.Directories, DatasetSyncState.Syncing, ct);

            var results = new List<(string Key, bool Success)>();

            // Refresh each dataset
            var datasets = new (string Key, Func<CancellationToken, Task<bool>> RefreshFunc)[]
            {
                (DatasetKeys.Directories, _ => RefreshDirectories(ct)),
                (DatasetKeys.Sites, _ => RefreshSites(ct)),
                (DatasetKeys.Balances, _ => RefreshBalances(ct)),
            };

            foreach (var (key, refreshFunc) in datasets)
            {
                try
                {
                    await _syncStateService.SetDatasetStateAsync(key, DatasetSyncState.Syncing, ct);
                    var success = await refreshFunc(ct);
                    await _syncStateService.RecordDatasetAttemptAsync(key, success, ct: ct);
                    results.Add((key, success));
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to refresh dataset {Key}.", key);
                    await _syncStateService.RecordDatasetAttemptAsync(key, false, ex.Message, ct);
                    results.Add((key, false));
                }
            }

            await _syncStateService.RecalculateGlobalStateAsync(ct);

            var allSuccess = results.All(r => r.Success);
            var anySuccess = results.Any(r => r.Success);

            if (allSuccess)
                return RefreshResult.Success;
            if (anySuccess)
                return RefreshResult.Partial;
            return RefreshResult.Failure;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task<RefreshResult> RefreshDatasetAsync(string datasetKey, CancellationToken ct = default)
    {
        if (!await _refreshLock.WaitAsync(0, ct))
        {
            _logger.Warning("Refresh already in progress.");
            return RefreshResult.Failure;
        }

        try
        {
            await _syncStateService.SetDatasetStateAsync(datasetKey, DatasetSyncState.Syncing, ct);

            bool success;
            try
            {
                success = datasetKey switch
                {
                    DatasetKeys.Directories => await RefreshDirectories(ct),
                    DatasetKeys.Sites => await RefreshSites(ct),
                    DatasetKeys.Balances => await RefreshBalances(ct),
                    _ => throw new NotSupportedException($"Dataset {datasetKey} refresh not implemented.")
                };

                await _syncStateService.RecordDatasetAttemptAsync(datasetKey, success, ct: ct);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to refresh dataset {Key}.", datasetKey);
                await _syncStateService.RecordDatasetAttemptAsync(datasetKey, false, ex.Message, ct);
                success = false;
            }

            await _syncStateService.RecalculateGlobalStateAsync(ct);

            return success ? RefreshResult.Success : RefreshResult.Failure;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async Task<bool> IsRefreshInProgressAsync(CancellationToken ct = default)
    {
        // Try to acquire lock without waiting
        var acquired = await _refreshLock.WaitAsync(0, ct);
        if (acquired)
        {
            _refreshLock.Release();
            return false;
        }
        return true;
    }

    private async Task<bool> RefreshDirectories(CancellationToken ct)
    {
        _logger.Information("Refreshing directories via directory workspace sync service.");
        var result = await _directoryWorkspaceSyncService.RefreshAsync(ct);
        return result.IsSuccess;
    }

    private Task<bool> RefreshSites(CancellationToken ct)
    {
        _logger.Information("Refreshing sites (placeholder).");
        return Task.FromResult(true);
    }

    private Task<bool> RefreshBalances(CancellationToken ct)
    {
        _logger.Information("Refreshing balances (placeholder).");
        return Task.FromResult(true);
    }
}
