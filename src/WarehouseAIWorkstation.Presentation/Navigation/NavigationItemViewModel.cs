using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Presentation.Navigation;

public sealed partial class NavigationItemViewModel : ObservableObject
{
    public NavigationItemViewModel(AppPageKey pageKey, string title, bool isEnabled = true)
    {
        PageKey = pageKey;
        Title = title;
        IsEnabled = isEnabled;
    }

    public AppPageKey PageKey { get; }
    public string Title { get; }

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private bool _isSelected;
}
