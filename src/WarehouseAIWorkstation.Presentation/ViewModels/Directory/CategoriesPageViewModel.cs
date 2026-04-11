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

    public CategoriesPageViewModel(ICategoriesDirectoryService service) : base("Категории")
    {
        _service = service;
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

    public async Task LoadAsync(CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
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

        SelectedRow = Rows.FirstOrDefault();
        State = PageState.Data;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntries()
    {
        return Rows.Where(x => x.IsSelected)
            .Select(x => new DirectorySelectionEntryViewModel(DirectoryEntityType.Category, x.Id, x.Name, x.ParentName, x.AiFlags))
            .ToArray();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();
}
