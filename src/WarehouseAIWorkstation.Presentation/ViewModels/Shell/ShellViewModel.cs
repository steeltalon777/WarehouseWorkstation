using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.Navigation;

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
            new(AppPageKey.Dashboard, "Главная"),
            new(AppPageKey.Chat, "AI Чат"),
            new(AppPageKey.Attachments, "Вложения"),
            new(AppPageKey.Evidence, "Анализ"),
            new(AppPageKey.Recommendations, "Рекомендации"),
            new(AppPageKey.ToolLog, "Журнал tools"),
            new(AppPageKey.Diagnostics, "Диагностика"),
            new(AppPageKey.Settings, "Настройки"),
            new(AppPageKey.OperationsTodo, "Операции (TODO)", false),
            new(AppPageKey.DirectoriesTodo, "Справочники (TODO)", false),
            new(AppPageKey.MonitoringTodo, "Мониторинг (TODO)", false)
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


