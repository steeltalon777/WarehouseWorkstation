using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

/// <summary>
/// ViewModel for the Root Settings > Sync section.
/// Displays global sync state, dataset states, and allows manual refresh.
/// </summary>
public sealed partial class SyncSettingsViewModel : PageViewModelBase
{
    private readonly ISyncStateService _syncStateService;
    private readonly IRefreshOrchestrator _orchestrator;
    private readonly IBootstrapSnapshotService _bootstrapService;
    private readonly ILogger _logger;

    [ObservableProperty]
    private string _globalStateText = "Unknown";

    [ObservableProperty]
    private ObservableCollection<DatasetStateItem> _datasets = new();

    [ObservableProperty]
    private BootstrapSnapshotSummary? _bootstrapSummary;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private string _refreshStatusText = "";

    public SyncSettingsViewModel(
        ISyncStateService syncStateService,
        IRefreshOrchestrator orchestrator,
        IBootstrapSnapshotService bootstrapService,
        ILogger logger) : base("Sync")
    {
        _syncStateService = syncStateService;
        _orchestrator = orchestrator;
        _bootstrapService = bootstrapService;
        _logger = logger.ForContext<SyncSettingsViewModel>();
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await ExecuteSafeAsync(async () =>
        {
            await LoadSyncStateAsync(ct);
            await LoadBootstrapSummaryAsync(ct);
        });
    }

    [RelayCommand]
    private async Task RefreshAllAsync()
    {
        if (IsRefreshing) return;

        await ExecuteSafeAsync(async () =>
        {
            IsRefreshing = true;
            RefreshStatusText = "Refreshing all datasets...";

            try
            {
                var result = await _orchestrator.RefreshAllAsync(CancellationToken.None);
                RefreshStatusText = result switch
                {
                    RefreshResult.Success => "All datasets refreshed successfully.",
                    RefreshResult.Partial => "Some datasets refreshed with errors.",
                    RefreshResult.Failure => "Refresh failed. Check logs for details.",
                    _ => "Unknown result."
                };

                await LoadSyncStateAsync(CancellationToken.None);
            }
            finally
            {
                IsRefreshing = false;
            }
        });
    }

    [RelayCommand]
    private async Task RefreshDatasetAsync(DatasetStateItem item)
    {
        if (IsRefreshing) return;

        await ExecuteSafeAsync(async () =>
        {
            IsRefreshing = true;
            RefreshStatusText = $"Refreshing dataset '{item.Key}'...";

            try
            {
                var result = await _orchestrator.RefreshDatasetAsync(item.Key, CancellationToken.None);
                RefreshStatusText = result == RefreshResult.Success
                    ? $"Dataset '{item.Key}' refreshed successfully."
                    : $"Failed to refresh dataset '{item.Key}'.";

                await LoadSyncStateAsync(CancellationToken.None);
            }
            finally
            {
                IsRefreshing = false;
            }
        });
    }

    private async Task ExecuteSafeAsync(Func<Task> action)
    {
        State = PageState.Loading;
        ErrorText = "";
        try
        {
            await action();
            State = PageState.Data;
        }
        catch (Exception ex)
        {
            State = PageState.Error;
            ErrorText = ex.Message;
            _logger.Error(ex, "Error in SyncSettingsViewModel");
        }
    }

    private async Task LoadSyncStateAsync(CancellationToken ct)
    {
        var globalState = await _syncStateService.GetGlobalStateAsync(ct);
        GlobalStateText = globalState.ToString();

        var datasetStates = await _syncStateService.GetAllDatasetStatesAsync(ct);
        Datasets.Clear();
        foreach (var ds in datasetStates)
        {
            Datasets.Add(new DatasetStateItem
            {
                Key = ds.DatasetKey,
                State = ds.State.ToString(),
                LastAttempt = ds.LastAttemptAt?.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss") ?? "Never",
                LastSuccess = ds.LastSuccessAt?.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss") ?? "Never",
                LastError = ds.LastErrorMessage ?? "—"
            });
        }
    }

    private async Task LoadBootstrapSummaryAsync(CancellationToken ct)
    {
        var snapshot = await _bootstrapService.GetSnapshotAsync(ct);
        if (snapshot != null)
        {
            BootstrapSummary = new BootstrapSnapshotSummary
            {
                ServerTime = snapshot.ServerTime,
                ProtocolVersion = snapshot.ProtocolVersion,
                DeviceContext = snapshot.DeviceContext,
                RootIdentitySummary = snapshot.RootIdentitySummary ?? "—",
                LastSyncStatus = snapshot.LastSyncStatus,
                LastSyncTimestamp = snapshot.LastSyncTimestamp ?? "Never"
            };
        }
    }
}

public partial class DatasetStateItem : ObservableObject
{
    [ObservableProperty] private string _key = string.Empty;
    [ObservableProperty] private string _state = string.Empty;
    [ObservableProperty] private string _lastAttempt = string.Empty;
    [ObservableProperty] private string _lastSuccess = string.Empty;
    [ObservableProperty] private string _lastError = string.Empty;
}

public partial class BootstrapSnapshotSummary : ObservableObject
{
    [ObservableProperty] private string _serverTime = string.Empty;
    [ObservableProperty] private string _protocolVersion = string.Empty;
    [ObservableProperty] private string _deviceContext = string.Empty;
    [ObservableProperty] private string _rootIdentitySummary = string.Empty;
    [ObservableProperty] private string _lastSyncStatus = string.Empty;
    [ObservableProperty] private string _lastSyncTimestamp = string.Empty;
}
