using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class CategoriesPageViewModel : PageViewModelBase
{
    private readonly ICategoriesDirectoryService _service;
    private readonly IDirectoryWorkspaceSyncService _syncService;

    public CategoriesPageViewModel(ICategoriesDirectoryService service, IDirectoryWorkspaceSyncService syncService) : base("Категории")
    {
        _service = service;
        _syncService = syncService;
        Rows = [];
        State = PageState.Data;
    }

    public ObservableCollection<DirectoryCategoryRowViewModel> Rows { get; }

    [ObservableProperty]
    private DirectoryCategoryRowViewModel? _selectedRow;

    [ObservableProperty]
    private string _search = string.Empty;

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
        var result = await _service.GetCategoriesAsync(Search, null, ActivityFilter, 1, PageSize, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось загрузить категории.";
            return;
        }

        Rows.Clear();
        foreach (var row in result.Value)
        {
            Rows.Add(new DirectoryCategoryRowViewModel(row));
        }

        SelectedRow = Rows.FirstOrDefault(row => string.Equals(row.Id, selectedId, StringComparison.OrdinalIgnoreCase)) ?? Rows.FirstOrDefault();
        StatusMessage = $"Loaded categories: {Rows.Count}.";
        State = PageState.Data;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntries()
    {
        return Rows.Where(static row => row.IsSelected)
            .Select(static row => new DirectorySelectionEntryViewModel(DirectoryEntityType.Category, row.Id, row.Name, row.ParentName, row.AiFlags))
            .ToArray();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(true);

    [RelayCommand]
    private void NewCategory()
    {
        ErrorText = string.Empty;
        State = PageState.Data;
        var row = new DirectoryCategoryRowViewModel(new DirectoryCategory { IsActive = true });
        Rows.Insert(0, row);
        SelectedRow = row;
        StatusMessage = "New category draft created.";
    }

    [RelayCommand]
    private async Task SaveSelectedAsync()
    {
        if (SelectedRow is null)
        {
            return;
        }

        ErrorText = string.Empty;
        var result = await _service.SaveCategoryAsync(SelectedRow.ToModel());
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось сохранить категорию.";
            return;
        }

        await LoadAsync();
        SelectedRow = Rows.FirstOrDefault(row => string.Equals(row.Id, result.Value?.Id, StringComparison.OrdinalIgnoreCase)) ?? SelectedRow;
        StatusMessage = "Category saved.";
    }

    [RelayCommand]
    private async Task DeactivateSelectedAsync()
    {
        if (SelectedRow is null || string.IsNullOrWhiteSpace(SelectedRow.Id))
        {
            return;
        }

        ErrorText = string.Empty;
        var result = await _service.DeactivateCategoryAsync(SelectedRow.Id);
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось деактивировать категорию.";
            return;
        }

        await LoadAsync();
        StatusMessage = "Category deactivated.";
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
        var result = await _service.DeleteInactiveCategoriesAsync(ids);
        if (!result.IsSuccess)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось удалить неактивные категории.";
            return;
        }

        await LoadAsync();
        StatusMessage = $"Inactive categories deleted: {result.Value}.";
    }
}
