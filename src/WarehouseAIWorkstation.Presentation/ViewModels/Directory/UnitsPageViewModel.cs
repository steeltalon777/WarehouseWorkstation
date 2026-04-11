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

    public UnitsPageViewModel(IUnitsDirectoryService service) : base("Единицы")
    {
        _service = service;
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

    public async Task LoadAsync(CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.GetUnitsAsync(SearchName, SearchSymbol, ActivityFilter, 1, PageSize, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось загрузить единицы.";
            return;
        }

        Rows.Clear();
        foreach (var row in result.Value)
        {
            Rows.Add(new DirectoryUnitRowViewModel(row));
        }

        SelectedRow = Rows.FirstOrDefault();
        State = PageState.Data;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntries()
    {
        return Rows.Where(x => x.IsSelected)
            .Select(x => new DirectorySelectionEntryViewModel(DirectoryEntityType.Unit, x.Id, x.Name, $"{x.Symbol} | sort {x.SortOrder}", x.AiFlags))
            .ToArray();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();
}
