using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Directory;

public sealed partial class DirectoryWorkspaceViewModel : PageViewModelBase
{
    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private bool _initialized;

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
        BatchPage.AfterApplyAsync = ReloadFromCacheAsync;
        State = PageState.Loading;
        StatusMessage = "Directory workspace ready. Press Refresh All to load data.";
    }

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ItemsPageViewModel ItemsPage { get; }
    public CategoriesPageViewModel CategoriesPage { get; }
    public UnitsPageViewModel UnitsPage { get; }
    public TreePageViewModel TreePage { get; }
    public BatchWorkspaceViewModel BatchPage { get; }
    public RecommendationsWorkspaceViewModel RecommendationsPage { get; }

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await ReloadWorkspaceAsync(refreshServer: false);
        _initialized = true;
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
    private void SyncSelection() => SyncBatchSelection();

    [RelayCommand]
    private Task RefreshAllAsync() => ReloadWorkspaceAsync(refreshServer: true);

    private Task ReloadFromCacheAsync() => ReloadWorkspaceAsync(refreshServer: false);

    private async Task ReloadWorkspaceAsync(bool refreshServer, CancellationToken ct = default)
    {
        await _loadGate.WaitAsync(ct);
        try
        {
            State = PageState.Loading;
            ErrorText = string.Empty;
            StatusMessage = refreshServer ? "Refreshing from server..." : "Loading from cache...";

            await ItemsPage.LoadAsync(refreshServer, ct);
            await CategoriesPage.LoadAsync(false, ct);
            await UnitsPage.LoadAsync(false, ct);
            await TreePage.LoadAsync(false, ct);
            await RecommendationsPage.LoadAsync(ct);
            SyncBatchSelection();

            ErrorText = string.Join(
                Environment.NewLine,
                new[]
                {
                    ItemsPage.ErrorText,
                    CategoriesPage.ErrorText,
                    UnitsPage.ErrorText,
                    TreePage.ErrorText,
                    RecommendationsPage.ErrorText
                }
                .Where(static value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase));

            if (string.IsNullOrEmpty(ErrorText))
            {
                StatusMessage = refreshServer ? "Refreshed successfully" : "Loaded from cache";
            }
            else
            {
                StatusMessage = "Loaded with errors";
            }
            State = PageState.Data;
        }
        catch (Exception ex)
        {
            ErrorText = $"Reload failed: {ex.Message}";
            StatusMessage = "Reload failed";
            State = PageState.Error;
        }
        finally
        {
            _loadGate.Release();
        }
    }
}
