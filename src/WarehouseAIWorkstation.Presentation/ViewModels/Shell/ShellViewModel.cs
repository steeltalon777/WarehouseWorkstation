using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.Navigation;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Shell;

public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;

    public ShellViewModel(
        INavigationService navigationService,
        StatusBarViewModel statusBar,
        NotificationCenterViewModel notificationCenter)
    {
        _navigationService = navigationService;
        StatusBar = statusBar;
        NotificationCenter = notificationCenter;

        NavigationItems = new ObservableCollection<NavigationItemViewModel>
        {
            new(AppPageKey.Dashboard, UiStrings.Nav_Dashboard),
            new(AppPageKey.Chat, UiStrings.Nav_Chat),
            new(AppPageKey.DirectoryWorkspace, UiStrings.Nav_DirectoryWorkspace),
            new(AppPageKey.Attachments, UiStrings.Nav_Attachments),
            new(AppPageKey.Evidence, UiStrings.Nav_Evidence),
            new(AppPageKey.Recommendations, UiStrings.Nav_Recommendations),
            new(AppPageKey.ToolLog, UiStrings.Nav_ToolLog),
            new(AppPageKey.Diagnostics, UiStrings.Nav_Diagnostics),
            new(AppPageKey.Settings, UiStrings.Nav_Settings)
        };

        _navigationService.CurrentPageChanged += (_, _) =>
        {
            CurrentPageViewModel = _navigationService.CurrentPageViewModel;
            UpdateSelection();
        };

        CurrentPageViewModel = _navigationService.CurrentPageViewModel;
        UpdateSelection();
    }

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }
    public StatusBarViewModel StatusBar { get; }
    public NotificationCenterViewModel NotificationCenter { get; }

    private object? _currentPageViewModel;
    public object? CurrentPageViewModel
    {
        get => _currentPageViewModel;
        private set => SetProperty(ref _currentPageViewModel, value);
    }

    [RelayCommand]
    private void Navigate(NavigationItemViewModel? item)
    {
        if (item is null || !item.IsEnabled)
        {
            return;
        }

        _navigationService.Navigate(item.PageKey);
    }

    private void UpdateSelection()
    {
        foreach (var item in NavigationItems)
        {
            item.IsSelected = item.PageKey == _navigationService.CurrentPageKey;
        }
    }
}


