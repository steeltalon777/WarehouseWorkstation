using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryWorkspaceViewModel : PageViewModelBase
{
    public DirectoryWorkspaceViewModel(
        ItemsPageViewModel itemsPage,
        CategoriesPageViewModel categoriesPage,
        UnitsPageViewModel unitsPage,
        TreePageViewModel treePage,
        BatchWorkspaceViewModel batchPage,
        RecommendationsWorkspaceViewModel recommendationsPage) : base("Directory Workspace")
    {
        ItemsPage = itemsPage;
        CategoriesPage = categoriesPage;
        UnitsPage = unitsPage;
        TreePage = treePage;
        BatchPage = batchPage;
        RecommendationsPage = recommendationsPage;
        State = PageState.Data;
        _ = InitializeAsync();
    }

    public ItemsPageViewModel ItemsPage { get; }
    public CategoriesPageViewModel CategoriesPage { get; }
    public UnitsPageViewModel UnitsPage { get; }
    public TreePageViewModel TreePage { get; }
    public BatchWorkspaceViewModel BatchPage { get; }
    public RecommendationsWorkspaceViewModel RecommendationsPage { get; }

    public async Task InitializeAsync()
    {
        await ItemsPage.LoadAsync();
        await CategoriesPage.LoadAsync();
        await UnitsPage.LoadAsync();
        await TreePage.LoadAsync();
        SyncBatchSelection();
    }

    public void SyncBatchSelection()
    {
        var selection = ItemsPage.GetSelectedEntries()
            .Concat(CategoriesPage.GetSelectedEntries())
            .Concat(UnitsPage.GetSelectedEntries())
            .Concat(RecommendationsPage.GetSelectedEntriesForBatch())
            .ToArray();
        BatchPage.ReplaceSelection(selection);
    }

    [RelayCommand]
    private void SyncSelection()
    {
        SyncBatchSelection();
    }
}
