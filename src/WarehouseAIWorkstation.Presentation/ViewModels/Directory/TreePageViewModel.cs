using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class TreePageViewModel : PageViewModelBase
{
    private readonly ICategoriesDirectoryService _categoriesService;
    private readonly IItemsDirectoryService _itemsService;

    public TreePageViewModel(ICategoriesDirectoryService categoriesService, IItemsDirectoryService itemsService) : base("Дерево")
    {
        _categoriesService = categoriesService;
        _itemsService = itemsService;
        Nodes = [];
        State = PageState.Data;
    }

    public ObservableCollection<TreeNodeViewModel> Nodes { get; }

    [ObservableProperty]
    private string _search = string.Empty;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        State = PageState.Loading;
        ErrorText = string.Empty;
        var categories = await _categoriesService.GetCategoriesAsync(Search, null, true, 1, 200, ct);
        var items = await _itemsService.GetItemsAsync(Search, null, null, true, 1, 200, ct);
        if (!categories.IsSuccess || categories.Value is null || !items.IsSuccess || items.Value is null)
        {
            State = PageState.Error;
            ErrorText = categories.Error ?? items.Error ?? "Не удалось построить дерево.";
            return;
        }

        Nodes.Clear();
        foreach (var category in categories.Value.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            Nodes.Add(new TreeNodeViewModel(category.Name, "category", category.AiFlags, items.Value.Count(item => string.Equals(item.CategoryName, category.Name, StringComparison.OrdinalIgnoreCase))));
        }

        State = PageState.Data;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    public sealed class TreeNodeViewModel
    {
        public TreeNodeViewModel(string title, string type, IReadOnlyList<string> flags, int itemCount)
        {
            Title = title;
            Type = type;
            FlagsDisplay = flags.Count == 0 ? "-" : string.Join(", ", flags);
            ItemCount = itemCount;
        }

        public string Title { get; }
        public string Type { get; }
        public string FlagsDisplay { get; }
        public int ItemCount { get; }
    }
}
