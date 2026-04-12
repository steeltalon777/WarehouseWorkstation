using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class TreePageViewModel : PageViewModelBase
{
    private const string UncategorizedKey = "__uncategorized__";
    private const string OrphanedKey = "__orphaned__";

    private readonly IDirectoryWorkspaceRepository _cache;
    private readonly IDirectoryWorkspaceSyncService _syncService;

    public TreePageViewModel(IDirectoryWorkspaceRepository cache, IDirectoryWorkspaceSyncService syncService) : base("Tree")
    {
        _cache = cache;
        _syncService = syncService;
        Nodes = [];
        StatusMessage = "Tree not loaded.";
        State = PageState.Data;
    }

    public ObservableCollection<TreeNodeViewModel> Nodes { get; }

    [ObservableProperty]
    private string _search = string.Empty;

    [ObservableProperty]
    private string _statusMessage;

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

        var categories = await _cache.GetAllCategoriesAsync(null, ct);
        var items = await _cache.GetAllItemsAsync(null, ct);
        var search = Search.Trim();
        var nodes = BuildNodes(categories, items, search);

        Nodes.Clear();
        foreach (var node in nodes)
        {
            Nodes.Add(node);
        }

        StatusMessage = $"Nodes: {Nodes.Count}. Categories: {categories.Count}. Items: {items.Count}.";
        State = PageState.Data;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(true);

    private static IReadOnlyList<TreeNodeViewModel> BuildNodes(IReadOnlyList<DirectoryCategory> categories, IReadOnlyList<DirectoryItem> items, string search)
    {
        var normalizedSearch = search.Trim();
        var hasSearch = !string.IsNullOrWhiteSpace(normalizedSearch);

        var categoryIds = new HashSet<string>(
            categories.Select(static category => NormalizeKey(category.Id)).Where(static key => !string.IsNullOrWhiteSpace(key)),
            StringComparer.OrdinalIgnoreCase);

        var categoryNameToId = categories
            .Where(static category => !string.IsNullOrWhiteSpace(category.Name) && !string.IsNullOrWhiteSpace(category.Id))
            .GroupBy(static category => category.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(static group => group.Key, static group => group.First().Id, StringComparer.OrdinalIgnoreCase);

        var categoriesByParent = new Dictionary<string, List<DirectoryCategory>>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in categories)
        {
            var parentKey = NormalizeKey(category.ParentId);
            if (!string.IsNullOrWhiteSpace(parentKey) && !categoryIds.Contains(parentKey))
            {
                parentKey = string.Empty;
            }

            if (!categoriesByParent.TryGetValue(parentKey, out var bucket))
            {
                bucket = [];
                categoriesByParent[parentKey] = bucket;
            }

            bucket.Add(category);
        }

        foreach (var bucket in categoriesByParent.Values)
        {
            bucket.Sort(static (left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name));
        }

        var itemsByCategoryKey = new Dictionary<string, List<DirectoryItem>>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items)
        {
            var key = NormalizeKey(item.CategoryId);
            if (string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(item.CategoryName) && categoryNameToId.TryGetValue(item.CategoryName.Trim(), out var resolvedId))
            {
                key = NormalizeKey(resolvedId);
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                key = UncategorizedKey;
            }
            else if (!categoryIds.Contains(key))
            {
                key = OrphanedKey;
            }

            if (!itemsByCategoryKey.TryGetValue(key, out var bucket))
            {
                bucket = [];
                itemsByCategoryKey[key] = bucket;
            }

            bucket.Add(item);
        }

        foreach (var bucket in itemsByCategoryKey.Values)
        {
            bucket.Sort(static (left, right) => StringComparer.CurrentCultureIgnoreCase.Compare(left.Name, right.Name));
        }

        var nodes = new List<TreeNodeViewModel>();
        if (categoriesByParent.TryGetValue(string.Empty, out var roots))
        {
            foreach (var root in roots)
            {
                nodes.AddRange(BuildCategoryBranch(root, 0, categoriesByParent, itemsByCategoryKey, normalizedSearch, hasSearch));
            }
        }

        AddSyntheticBucket(nodes, "Uncategorized", "group", 0, itemsByCategoryKey, UncategorizedKey, normalizedSearch, hasSearch, "items without category");
        AddSyntheticBucket(nodes, "Orphaned references", "group", 0, itemsByCategoryKey, OrphanedKey, normalizedSearch, hasSearch, "items point to missing category");

        return nodes;
    }

    private static IReadOnlyList<TreeNodeViewModel> BuildCategoryBranch(
        DirectoryCategory category,
        int depth,
        IReadOnlyDictionary<string, List<DirectoryCategory>> categoriesByParent,
        IReadOnlyDictionary<string, List<DirectoryItem>> itemsByCategoryKey,
        string search,
        bool hasSearch)
    {
        var categoryKey = NormalizeKey(category.Id);
        var childCategoryNodes = new List<TreeNodeViewModel>();
        if (categoriesByParent.TryGetValue(categoryKey, out var children))
        {
            foreach (var child in children)
            {
                childCategoryNodes.AddRange(BuildCategoryBranch(child, depth + 1, categoriesByParent, itemsByCategoryKey, search, hasSearch));
            }
        }

        var itemNodes = new List<TreeNodeViewModel>();
        var matchingItems = new List<DirectoryItem>();
        if (itemsByCategoryKey.TryGetValue(categoryKey, out var items))
        {
            foreach (var item in items)
            {
                if (hasSearch && !MatchesSearch(item.Name, search) && !MatchesSearch(item.Sku, search) && !MatchesSearch(item.Description, search))
                {
                    continue;
                }

                matchingItems.Add(item);
                itemNodes.Add(new TreeNodeViewModel(
                    item.Name,
                    "item",
                    depth + 1,
                    item.AiFlags,
                    0,
                    0,
                    item.IsActive,
                    item.Sku,
                    item.Description));
            }
        }

        var selfMatches = !hasSearch
            || MatchesSearch(category.Name, search)
            || MatchesSearch(category.Code, search)
            || category.AiFlags.Any(flag => MatchesSearch(flag, search));

        if (!selfMatches && childCategoryNodes.Count == 0 && itemNodes.Count == 0)
        {
            return Array.Empty<TreeNodeViewModel>();
        }

        var nodes = new List<TreeNodeViewModel>
        {
            new(
                category.Name,
                "category",
                depth,
                category.AiFlags,
                children?.Count ?? 0,
                matchingItems.Count,
                category.IsActive,
                category.Code,
                category.ParentName)
        };
        nodes.AddRange(childCategoryNodes);
        nodes.AddRange(itemNodes);
        return nodes;
    }

    private static void AddSyntheticBucket(
        ICollection<TreeNodeViewModel> nodes,
        string title,
        string type,
        int depth,
        IReadOnlyDictionary<string, List<DirectoryItem>> itemsByCategoryKey,
        string key,
        string search,
        bool hasSearch,
        string warning)
    {
        if (!itemsByCategoryKey.TryGetValue(key, out var bucket) || bucket.Count == 0)
        {
            return;
        }

        var childNodes = new List<TreeNodeViewModel>();
        foreach (var item in bucket)
        {
            if (hasSearch && !MatchesSearch(item.Name, search) && !MatchesSearch(item.Sku, search) && !MatchesSearch(item.Description, search))
            {
                continue;
            }

            childNodes.Add(new TreeNodeViewModel(
                item.Name,
                "item",
                depth + 1,
                item.AiFlags,
                0,
                0,
                item.IsActive,
                item.Sku,
                item.Description));
        }

        if (hasSearch && childNodes.Count == 0 && !MatchesSearch(title, search))
        {
            return;
        }

        nodes.Add(new TreeNodeViewModel(title, type, depth, [warning], 0, childNodes.Count, true, null, null));
        foreach (var child in childNodes)
        {
            nodes.Add(child);
        }
    }

    private static bool MatchesSearch(string? value, string search)
        => !string.IsNullOrWhiteSpace(value) && value.Contains(search, StringComparison.OrdinalIgnoreCase);

    private static string NormalizeKey(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    public sealed class TreeNodeViewModel
    {
        public TreeNodeViewModel(
            string title,
            string type,
            int depth,
            IReadOnlyList<string> flags,
            int childCategoryCount,
            int childItemCount,
            bool isActive,
            string? code,
            string? detail)
        {
            Title = title;
            Type = type;
            Depth = depth;
            FlagsDisplay = flags.Count == 0 ? "-" : string.Join(", ", flags);
            ChildCategoryCount = childCategoryCount;
            ChildItemCount = childItemCount;
            IsActive = isActive;
            Code = string.IsNullOrWhiteSpace(code) ? "-" : code;
            Detail = string.IsNullOrWhiteSpace(detail) ? "-" : detail;
        }

        public string Title { get; }

        public string TitleDisplay => $"{new string(' ', Depth * 2)}{Title}";

        public string Type { get; }

        public int Depth { get; }

        public int ChildCategoryCount { get; }

        public int ChildItemCount { get; }

        public bool IsActive { get; }

        public string Code { get; }

        public string Detail { get; }

        public string FlagsDisplay { get; }
    }
}
