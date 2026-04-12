using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System.Collections.ObjectModel;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Storage;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

/// <summary>
/// ViewModel for the Root Settings > Logs & Diagnostics section.
/// Displays logs summary, sync metadata, and allows diagnostics export.
/// </summary>
public sealed partial class LogsDiagnosticsViewModel : PageViewModelBase
{
    private readonly IToolLogRepository _toolLogRepo;
    private readonly IOperationHistoryRepository _historyRepo;
    private readonly IStorageDiagnostics _storageDiagnostics;
    private readonly IDiagnosticsExportService _exportService;
    private readonly ILogger _logger;

    [ObservableProperty]
    private ObservableCollection<ToolLogLine> _recentToolLogs = new();

    [ObservableProperty]
    private string _storageStateText = "";

    [ObservableProperty]
    private string _schemaVersionText = "";

    [ObservableProperty]
    private string _migrationHistoryText = "";

    [ObservableProperty]
    private string _exportStatusText = "";

    [ObservableProperty]
    private bool _isExporting;

    public LogsDiagnosticsViewModel(
        IToolLogRepository toolLogRepo,
        IOperationHistoryRepository historyRepo,
        IStorageDiagnostics storageDiagnostics,
        IDiagnosticsExportService exportService,
        ILogger logger) : base("Logs & Diagnostics")
    {
        _toolLogRepo = toolLogRepo;
        _historyRepo = historyRepo;
        _storageDiagnostics = storageDiagnostics;
        _exportService = exportService;
        _logger = logger.ForContext<LogsDiagnosticsViewModel>();
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await ExecuteSafeAsync(async () =>
        {
            await LoadRecentToolLogsAsync(ct);
            await LoadStorageDiagnosticsAsync(ct);
        });
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            await LoadRecentToolLogsAsync(CancellationToken.None);
            await LoadStorageDiagnosticsAsync(CancellationToken.None);
        });
    }

    [RelayCommand]
    private async Task ExportDiagnosticsAsync()
    {
        if (IsExporting) return;

        await ExecuteSafeAsync(async () =>
        {
            IsExporting = true;
            ExportStatusText = "Exporting diagnostics...";

            try
            {
                var result = await _exportService.ExportAsync(null, CancellationToken.None);
                ExportStatusText = result.Success
                    ? $"Diagnostics exported to: {result.FilePath}"
                    : $"Export failed: {result.ErrorMessage}";
            }
            finally
            {
                IsExporting = false;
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
            _logger.Error(ex, "Error in LogsDiagnosticsViewModel");
        }
    }

    private async Task LoadRecentToolLogsAsync(CancellationToken ct)
    {
        var logs = await _toolLogRepo.GetRecentEntriesAsync(100, ct);
        RecentToolLogs.Clear();
        foreach (var log in logs)
        {
            RecentToolLogs.Add(new ToolLogLine
            {
                Id = log.Id,
                ToolName = log.ToolName,
                Status = log.Status.ToString(),
                Summary = log.Summary,
                ErrorMessage = log.ErrorMessage ?? "—",
                LatencyMs = log.LatencyMs,
                ExecutedAt = log.ExecutedAt.ToString("yyyy-MM-dd HH:mm:ss")
            });
        }
    }

    private async Task LoadStorageDiagnosticsAsync(CancellationToken ct)
    {
        var state = await _storageDiagnostics.GetStorageStateAsync(ct);
        StorageStateText = state.ToString();

        var schema = await _storageDiagnostics.GetCurrentSchemaAsync(ct);
        SchemaVersionText = schema != null
            ? $"Version: {schema.Version}, Applied: {schema.AppliedAt:yyyy-MM-dd HH:mm:ss}"
            : "No schema found";

        var history = await _storageDiagnostics.GetMigrationHistoryAsync(ct);
        MigrationHistoryText = history.Count > 0
            ? string.Join("\n", history.Select(m =>
                $"v{m.Version}: {m.Name} — {(m.Success ? "OK" : $"FAILED: {m.ErrorMessage}")}"))
            : "No migrations applied";
    }
}

public partial class ToolLogLine : ObservableObject
{
    [ObservableProperty] private long _id;
    [ObservableProperty] private string _toolName = string.Empty;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _summary = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private long _latencyMs;
    [ObservableProperty] private string _executedAt = string.Empty;
}
