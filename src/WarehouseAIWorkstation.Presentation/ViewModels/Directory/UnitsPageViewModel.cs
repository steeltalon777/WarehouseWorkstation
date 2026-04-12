using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class UnitsPageViewModel : PageViewModelBase
{
    private readonly IUnitsDirectoryService _service;
    private readonly IDirectoryWorkspaceSyncService _syncService;

    public UnitsPageViewModel(IUnitsDirectoryService service, IDirectoryWorkspaceSyncService syncService) : base("Единицы")
    {
        _service = service;
        _syncService = syncService;
        Rows = [];
        State = PageState.Data;
    }

    public ObservableCollection<DirectoryUnitRowViewModel> Rows { get; }

    [ObservableProperty]
    private DirectoryUnitRowViewModel? _selectedRow;

    [ObservableProperty]
    private string _searchName = string.Empty;

    [ObservableProperty]
    private string _searchSymbol = string.Empty;

    [ObservableProperty]
    private bool? _activityFilter = true;

    [ObservableProperty]
    private int _pageSize = 50;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public async Task LoadAsync(bool refreshServer = false, CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;

        if (refreshServer)
        {
            var refresh = await _syncService.RefreshAsync(ct);
            if (!refresh.IsSuccess)
            {
                ErrorText = refresh.Error ?? string.Empty;
            }
        }

        var selectedId = SelectedRow?.Id;
        var result = await _service.GetUnitsAsync(SearchName, SearchSymbol, ActivityFilter, 1, PageSize, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось загрузить единицы измерения.";
            return;
        }

        Rows.Clear();
        foreach (var row in result.Value)
        {
            Rows.Add(new DirectoryUnitRowViewModel(row));
        }

        SelectedRow = Rows.FirstOrDefault(row => string.Equals(row.Id, selectedId, StringComparison.OrdinalIgnoreCase)) ?? Rows.FirstOrDefault();
        StatusMessage = $"Loaded units: {Rows.Count}.";
        State = PageState.Data;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntries()
    {
        return Rows.Where(static row => row.IsSelected)
            .Select(static row => new DirectorySelectionEntryViewModel(DirectoryEntityType.Unit, row.Id, row.Name, $"{row.Symbol} | sort {row.SortOrder}", row.AiFlags))
            .ToArray();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(true);

    [RelayCommand]
    private void NewUnit()
    {
        ErrorText = string.Empty;
        State = PageState.Data;
        var row = new DirectoryUnitRowViewModel(new DirectoryUnit { IsActive = true });
        Rows.Insert(0, row);
        SelectedRow = row;
        StatusMessage = "New unit draft created.";
    }

    [RelayCommand]
    private async Task SaveSelectedAsync()
    {
        if (SelectedRow is null)
        {
            return;
        }

        ErrorText = string.Empty;
        var result = await _service.SaveUnitAsync(SelectedRow.ToModel());
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось сохранить единицу измерения.";
            return;
        }

        await LoadAsync();
        SelectedRow = Rows.FirstOrDefault(row => string.Equals(row.Id, result.Value?.Id, StringComparison.OrdinalIgnoreCase)) ?? SelectedRow;
        StatusMessage = "Unit saved.";
    }

    [RelayCommand]
    private async Task DeactivateSelectedAsync()
    {
        if (SelectedRow is null || string.IsNullOrWhiteSpace(SelectedRow.Id))
        {
            return;
        }

        ErrorText = string.Empty;
        var result = await _service.DeactivateUnitAsync(SelectedRow.Id);
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось деактивировать единицу измерения.";
            return;
        }

        await LoadAsync();
        StatusMessage = "Unit deactivated.";
    }

    [RelayCommand]
    private async Task DeleteInactiveSelectedAsync()
    {
        var ids = Rows.Where(static row => row.IsSelected)
            .Select(static row => row.Id)
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .ToArray();

        if (ids.Length == 0 && SelectedRow is not null && !string.IsNullOrWhiteSpace(SelectedRow.Id))
        {
            ids = [SelectedRow.Id];
        }

        ErrorText = string.Empty;
        var result = await _service.DeleteInactiveUnitsAsync(ids);
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось удалить неактивные единицы измерения.";
            return;
        }

        await LoadAsync();
        StatusMessage = $"Inactive units deleted: {result.Value}.";
    }
}
