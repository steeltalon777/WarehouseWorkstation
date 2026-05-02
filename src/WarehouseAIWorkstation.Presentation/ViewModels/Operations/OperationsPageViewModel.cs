using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Operations;

public partial class OperationsPageViewModel : PageViewModelBase
{
    private readonly OperationService _operationService;
    private readonly ICurrentSessionService _sessionService;
    private readonly ILogger _logger;

    public OperationsPageViewModel(
        OperationService operationService,
        ICurrentSessionService sessionService,
        ILogger logger) : base(UiStrings.Nav_Operations)
    {
        _operationService = operationService;
        _sessionService = sessionService;
        _logger = logger.ForContext<OperationsPageViewModel>();

        CreateOperationCommand = new RelayCommand(OpenCreateOperationDialog);
        ExportToCsvCommand = new RelayCommand(ExportToCsv);
    }

    [ObservableProperty]
    private ObservableCollection<OperationHistoryEntry> _operations = [];

    [ObservableProperty]
    private OperationHistoryEntry? _selectedOperation;

    [ObservableProperty]
    private DateTime _filterFrom = DateTime.Today.AddDays(-7);

    [ObservableProperty]
    private DateTime _filterTo = DateTime.Today.AddDays(1);

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isCreateDialogOpen;

    [ObservableProperty]
    private string _dialogOperationType = "move";

    [ObservableProperty]
    private string _dialogSourceSite = string.Empty;

    [ObservableProperty]
    private string _dialogDestinationSite = string.Empty;

    [ObservableProperty]
    private string _dialogItemCode = string.Empty;

    [ObservableProperty]
    private double _dialogQuantity = 1;

    [ObservableProperty]
    private string _dialogUnit = "шт";

    [ObservableProperty]
    private string _dialogComment = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _availableSites = [];

    [ObservableProperty]
    private ObservableCollection<string> _availableOperationTypes =
    [
        "move",
        "write_off",
        "inventory"
    ];

    /// <summary>
    /// Событие для уведомления о создании операции (для показа уведомления).
    /// </summary>
    public event Action<OperationHistoryEntry>? OperationCreated;

    public ICommand CreateOperationCommand { get; }
    public ICommand ExportToCsvCommand { get; }

    public IReadOnlyList<OperationHistoryEntry> FilteredOperations
    {
        get
        {
            return Operations.Where(op =>
                op.ExecutedAt >= FilterFrom &&
                op.ExecutedAt <= FilterTo &&
                (string.IsNullOrEmpty(SearchText) ||
                 op.OperationId.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                 op.OperationType.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                 (op.ExecutedBy ?? "").Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }
    }

    /// <summary>
    /// Предзаполнить item code (вызов из Balances context menu).
    /// </summary>
    public void PreFillItemCode(string itemCode)
    {
        DialogItemCode = itemCode;
        OpenCreateOperationDialog();
    }

    /// <summary>
    /// Фильтровать по item code (вызов из Balances context menu).
    /// </summary>
    public void FilterByItemCode(string itemCode)
    {
        SearchText = itemCode;
        _ = LoadOperationsAsync();
    }

    [RelayCommand]
    private async Task LoadOperationsAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            var operations = await _operationService.GetOperationsByDateRangeAsync(FilterFrom, FilterTo);
            Operations.Clear();
            foreach (var op in operations)
            {
                Operations.Add(op);
            }
            OnPropertyChanged(nameof(FilteredOperations));
        });
    }

    private void OpenCreateOperationDialog()
    {
        // Check role permissions
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            StatusMessage = "Нет активной сессии";
            return;
        }

        var role = session.Role?.ToLowerInvariant() ?? string.Empty;
        if (role is "warehouseman")
        {
            StatusMessage = "Недостаточно прав для создания операций";
            _logger.Warning("User {User} attempted to create operation without permission", session.Username);
            return;
        }

        IsCreateDialogOpen = true;
    }

    [RelayCommand]
    private async Task SubmitCreateOperationAsync()
    {
        await ExecuteSafeAsync(async () =>
        {
            // Validation
            if (string.IsNullOrWhiteSpace(DialogItemCode))
            {
                StatusMessage = "Укажите код ТМЦ";
                return;
            }

            if (DialogQuantity <= 0)
            {
                StatusMessage = "Количество должно быть больше нуля";
                return;
            }

            if (DialogOperationType == "move" && string.IsNullOrWhiteSpace(DialogDestinationSite))
            {
                StatusMessage = "Для перемещения укажите склад назначения";
                return;
            }

            var request = new OperationCreateRequest
            {
                OperationType = DialogOperationType,
                Description = $"{GetOperationTypeDisplayName(DialogOperationType)}: {DialogItemCode} ({DialogQuantity} {DialogUnit})" +
                              (string.IsNullOrWhiteSpace(DialogComment) ? "" : $" — {DialogComment}"),
                ExecutedBy = _sessionService.CurrentSession?.Username ?? "current_user",
                Payload = $"{{\"itemCode\":\"{DialogItemCode}\",\"quantity\":{DialogQuantity},\"unit\":\"{DialogUnit}\",\"sourceSite\":\"{DialogSourceSite}\",\"destSite\":\"{DialogDestinationSite}\"}}"
            };

            var id = await _operationService.CreateOperationAsync(request);
            StatusMessage = $"Операция создана (ID: {id})";
            _logger.Information("Operation created: {Id}, type: {Type}, by: {User}",
                id, DialogOperationType, request.ExecutedBy);

            // Close dialog
            IsCreateDialogOpen = false;
            ResetDialogFields();

            // Reload operations
            await LoadOperationsAsync();

            // Notify subscribers
            var newOp = new OperationHistoryEntry
            {
                OperationId = id.ToString(),
                OperationType = request.OperationType,
                Description = request.Description,
                ExecutedBy = request.ExecutedBy,
                ExecutedAt = request.ExecutedAt ?? DateTime.UtcNow
            };
            OperationCreated?.Invoke(newOp);
        });
    }

    [RelayCommand]
    private void CancelCreateOperation()
    {
        IsCreateDialogOpen = false;
        ResetDialogFields();
    }

    [RelayCommand]
    private async Task FilterByDateRangeAsync()
    {
        await LoadOperationsAsync();
    }

    private void ExportToCsv()
    {
        try
        {
            var filtered = FilteredOperations;
            if (filtered.Count == 0)
            {
                StatusMessage = "Нет данных для экспорта";
                return;
            }

            var csv = new StringBuilder();
            csv.AppendLine("ID,Тип,Описание,Исполнитель,Дата");
            foreach (var op in filtered)
            {
                csv.AppendLine($"\"{op.OperationId}\",\"{op.OperationType}\",\"{op.Description}\",\"{op.ExecutedBy}\",\"{op.ExecutedAt:dd.MM.yyyy HH:mm}\"");
            }

            var filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                $"Operations_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");

            File.WriteAllText(filePath, csv.ToString(), System.Text.Encoding.UTF8);
            StatusMessage = $"Экспорт завершён: {filePath}";
            _logger.Information("Operations exported to {FilePath}", filePath);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to export operations");
            StatusMessage = $"Ошибка экспорта: {ex.Message}";
        }
    }

    private void ResetDialogFields()
    {
        DialogOperationType = "move";
        DialogSourceSite = string.Empty;
        DialogDestinationSite = string.Empty;
        DialogItemCode = string.Empty;
        DialogQuantity = 1;
        DialogUnit = "шт";
        DialogComment = string.Empty;
    }

    private static string GetOperationTypeDisplayName(string type)
    {
        return type switch
        {
            "move" => "Перемещение",
            "write_off" => "Списание",
            "inventory" => "Инвентаризация",
            _ => type
        };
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
            _logger.Error(ex, "Error in OperationsPageViewModel");
        }
    }
}
