using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class ItemsPageViewModel : PageViewModelBase
{
    private readonly IItemsDirectoryService _service;

    public ItemsPageViewModel(IItemsDirectoryService service) : base("ТМЦ")
    {
        _service = service;
        Rows = [];
        State = PageState.Data;
    }

    public ObservableCollection<DirectoryItemRowViewModel> Rows { get; }

    [ObservableProperty]
    private DirectoryItemRowViewModel? _selectedRow;

    [ObservableProperty]
    private string _searchName = string.Empty;

    [ObservableProperty]
    private string _searchSku = string.Empty;

    [ObservableProperty]
    private bool? _activityFilter = true;

    [ObservableProperty]
    private int _pageSize = 50;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var result = await _service.GetItemsAsync(SearchName, SearchSku, null, ActivityFilter, 1, PageSize, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            State = PageState.Error;
            ErrorText = result.Error ?? "Не удалось загрузить ТМЦ.";
            return;
        }

        Rows.Clear();
        foreach (var row in result.Value)
        {
            Rows.Add(new DirectoryItemRowViewModel(row));
        }

        SelectedRow = Rows.FirstOrDefault();
        State = PageState.Data;
    }

    public IReadOnlyList<DirectorySelectionEntryViewModel> GetSelectedEntries()
    {
        return Rows.Where(x => x.IsSelected)
            .Select(x => new DirectorySelectionEntryViewModel(DirectoryEntityType.Item, x.Id, x.Name, $"{x.Sku} | {x.CategoryName} | {x.UnitName}", x.AiFlags))
            .ToArray();
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();
}
