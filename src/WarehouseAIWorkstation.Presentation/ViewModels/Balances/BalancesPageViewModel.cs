using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Balances;

public partial class BalancesPageViewModel : PageViewModelBase
{
    private readonly BalanceService _balanceService;
    private readonly ILogger _logger;
    private readonly ICurrentSessionService _sessionService;
    private System.Timers.Timer? _autoRefreshTimer;

    public BalancesPageViewModel(
        BalanceService balanceService,
        ILogger logger,
        ICurrentSessionService sessionService) : base(UiStrings.Nav_Balances)
    {
        _balanceService = balanceService;
        _logger = logger.ForContext<BalancesPageViewModel>();
        _sessionService = sessionService;

        // Commands for context menu
        CreateOperationFromBalanceCommand = new RelayCommand<Balance>(CreateOperationFromBalance);
        ShowOperationHistoryFromBalanceCommand = new RelayCommand<Balance>(ShowOperationHistoryFromBalance);
    }

    [ObservableProperty]
    private ObservableCollection<Balance> _balances = [];

    [ObservableProperty]
    private Balance? _selectedBalance;

    [ObservableProperty]
    private string _filterByItemCode = string.Empty;

    [ObservableProperty]
    private string _filterBySite = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _availableSites = [];

    [ObservableProperty]
    private ObservableCollection<SiteBalanceInfo> _siteBalanceDistribution = [];

    [ObservableProperty]
    private bool _isAutoRefreshEnabled;

    [ObservableProperty]
    private string _autoRefreshStatus = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>
    /// Команда создания операции из выбранного баланса (контекстное меню).
    /// </summary>
    public ICommand CreateOperationFromBalanceCommand { get; }

    /// <summary>
    /// Команда показа истории операций для выбранного баланса (контекстное меню).
    /// </summary>
    public ICommand ShowOperationHistoryFromBalanceCommand { get; }

    /// <summary>
    /// Событие для навигации к Operations Workspace с предзаполненным item.
    /// </summary>
    public event Action<string?>? NavigateToOperations;

    /// <summary>
    /// Событие для фильтрации Operations Workspace по item.
    /// </summary>
    public event Action<string?>? FilterOperationsByItem;

    public IReadOnlyList<Balance> FilteredBalances
    {
        get
        {
            return Balances.Where(b =>
                (string.IsNullOrEmpty(FilterByItemCode) || b.ItemId.Contains(FilterByItemCode, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(FilterBySite) || b.SiteId.Equals(FilterBySite, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }
    }

    /// <summary>
    /// Инициализация таймера автообновления.
    /// </summary>
    public void InitializeAutoRefresh()
    {
        _autoRefreshTimer = new System.Timers.Timer(TimeSpan.FromMinutes(5).TotalMilliseconds);
        _autoRefreshTimer.Elapsed += async (_, _) => await AutoRefreshAsync();
        _autoRefreshTimer.AutoReset = true;
        UpdateAutoRefreshState();
    }

    public void Dispose()
    {
        _autoRefreshTimer?.Stop();
        _autoRefreshTimer?.Dispose();
        _autoRefreshTimer = null;
    }

    [RelayCommand]
    private async Task LoadBalancesAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            var balances = await _balanceService.GetAllBalancesAsync();
            Balances.Clear();
            foreach (var balance in balances)
            {
                Balances.Add(balance);
            }

            UpdateAvailableSites();
            UpdateSiteBalanceDistribution();
            OnPropertyChanged(nameof(FilteredBalances));
        });
    }

    [RelayCommand]
    private async Task RefreshBalancesAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            await _balanceService.RefreshBalancesFromSyncAsync();
            await LoadBalancesAsync();
        });
    }

    [RelayCommand]
    private async Task ExportToCsvAsync()
    {
        try
        {
            var filtered = FilteredBalances;
            if (filtered.Count == 0)
            {
                StatusMessage = "Нет данных для экспорта";
                return;
            }

            var csv = new StringBuilder();
            csv.AppendLine("Код ТМЦ,Наименование,Склад,Количество,Ед. изм.,Обновлено");
            foreach (var b in filtered)
            {
                csv.AppendLine($"{b.ItemId},{b.ItemId},{b.SiteId},{b.Quantity},{b.Unit},{b.LastSyncedAt:dd.MM.yyyy HH:mm}");
            }

            var filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                $"Balances_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");

            await File.WriteAllTextAsync(filePath, csv.ToString(), System.Text.Encoding.UTF8);
            StatusMessage = $"Экспорт завершён: {filePath}";
            _logger.Information("Balances exported to {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to export balances");
            StatusMessage = $"Ошибка экспорта: {ex.Message}";
        }
    }

    partial void OnFilterByItemCodeChanged(string value)
    {
        OnPropertyChanged(nameof(FilteredBalances));
        UpdateSiteBalanceDistribution();
    }

    partial void OnFilterBySiteChanged(string value)
    {
        OnPropertyChanged(nameof(FilteredBalances));
        UpdateSiteBalanceDistribution();
    }

    partial void OnIsAutoRefreshEnabledChanged(bool value)
    {
        UpdateAutoRefreshState();
    }

    private async Task AutoRefreshAsync()
    {
        if (!IsAutoRefreshEnabled) return;
        await LoadBalancesAsync();
        AutoRefreshStatus = $"Обновлено: {DateTime.Now:HH:mm:ss}";
    }

    private void UpdateAutoRefreshState()
    {
        if (_autoRefreshTimer == null) return;

        if (IsAutoRefreshEnabled)
        {
            _autoRefreshTimer.Start();
            AutoRefreshStatus = $"Автообновление: каждые 5 мин";
        }
        else
        {
            _autoRefreshTimer.Stop();
            AutoRefreshStatus = "Автообновление отключено";
        }
    }

    private void UpdateAvailableSites()
    {
        var sites = Balances.Select(b => b.SiteId).Distinct().OrderBy(s => s).ToList();
        AvailableSites.Clear();
        foreach (var site in sites)
        {
            AvailableSites.Add(site);
        }
    }

    private void UpdateSiteBalanceDistribution()
    {
        var filtered = FilteredBalances;
        var distribution = filtered
            .GroupBy(b => b.SiteId)
            .Select(g => new SiteBalanceInfo
            {
                SiteName = g.Key,
                TotalQuantity = g.Sum(b => b.Quantity),
                ItemCount = g.Count()
            })
            .OrderByDescending(x => x.TotalQuantity)
            .ToList();

        SiteBalanceDistribution.Clear();
        foreach (var info in distribution)
        {
            SiteBalanceDistribution.Add(info);
        }
    }

    private void CreateOperationFromBalance(Balance? balance)
    {
        if (balance is null) return;
        _logger.Information("Creating operation from balance: {ItemId} at {SiteId}", balance.ItemId, balance.SiteId);
        NavigateToOperations?.Invoke(balance.ItemId);
    }

    private void ShowOperationHistoryFromBalance(Balance? balance)
    {
        if (balance is null) return;
        _logger.Information("Showing operation history for item: {ItemId}", balance.ItemId);
        FilterOperationsByItem?.Invoke(balance.ItemId);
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
            _logger.Error(ex, "Error in BalancesPageViewModel");
        }
    }
}

/// <summary>
/// Модель данных для графика распределения остатков по складам.
/// </summary>
public partial class SiteBalanceInfo : ObservableObject
{
    [ObservableProperty]
    private string _siteName = string.Empty;

    [ObservableProperty]
    private double _totalQuantity;

    [ObservableProperty]
    private int _itemCount;
}
