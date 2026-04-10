using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class NavigationService : INavigationService
{
    private readonly IReadOnlyDictionary<AppPageKey, object> _pages;

    public NavigationService(IReadOnlyDictionary<AppPageKey, object> pages)
    {
        _pages = pages;
        CurrentPageKey = AppPageKey.Dashboard;
        CurrentPageViewModel = _pages[CurrentPageKey];
    }

    public object? CurrentPageViewModel { get; private set; }

    public AppPageKey CurrentPageKey { get; private set; }

    public event EventHandler? CurrentPageChanged;

    public void Navigate(AppPageKey pageKey)
    {
        if (!_pages.TryGetValue(pageKey, out var viewModel))
        {
            return;
        }

        CurrentPageKey = pageKey;
        CurrentPageViewModel = viewModel;
        CurrentPageChanged?.Invoke(this, EventArgs.Empty);
    }
}
