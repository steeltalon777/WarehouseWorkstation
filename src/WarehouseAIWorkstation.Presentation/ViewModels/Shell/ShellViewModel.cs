using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Presentation.Navigation;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Shell;

public sealed partial class ShellViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly ICurrentSessionService _sessionService;
    private readonly IRoleAwareNavigationResolver _navResolver;
    private readonly IAiVisibilityResolver _aiVisibilityResolver;
    private readonly ILogoutService _logoutService;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private object? _currentPageViewModel;

    [ObservableProperty]
    private string _currentDisplayName = string.Empty;

    [ObservableProperty]
    private string _currentRole = string.Empty;

    [ObservableProperty]
    private string _currentSiteContext = string.Empty;

    [ObservableProperty]
    private string _currentTokenStatus = string.Empty;

    [ObservableProperty]
    private string _currentAiStatus = string.Empty;

    [ObservableProperty]
    private bool _isRootUser;

    [ObservableProperty]
    private string _batchStateSummary = string.Empty;

    [ObservableProperty]
    private bool _canStop = false;

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; } = new();

    public StatusBarViewModel StatusBar { get; }

    public NotificationCenterViewModel NotificationCenter { get; }

    public ShellViewModel(
        INavigationService navigationService,
        ICurrentSessionService sessionService,
        IRoleAwareNavigationResolver navResolver,
        IAiVisibilityResolver aiVisibilityResolver,
        ILogoutService logoutService,
        ISettingsService settingsService,
        StatusBarViewModel statusBar,
        NotificationCenterViewModel notificationCenter)
    {
        _navigationService = navigationService;
        _sessionService = sessionService;
        _navResolver = navResolver;
        _aiVisibilityResolver = aiVisibilityResolver;
        _logoutService = logoutService;
        _settingsService = settingsService;
        StatusBar = statusBar;
        NotificationCenter = notificationCenter;

        _navigationService.CurrentPageChanged += (_, _) =>
        {
            CurrentPageViewModel = _navigationService.CurrentPageViewModel;
            UpdateSelection();
        };

        _sessionService.SessionChanged += OnSessionChanged;

        RebuildNavigation();
        UpdateIdentityBlock();
    }

    private void OnSessionChanged()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            RebuildNavigation();
            UpdateIdentityBlock();
        });
    }

    private void RebuildNavigation()
    {
        NavigationItems.Clear();

        var visiblePages = _navResolver.GetVisiblePages();
        var allItems = new Dictionary<AppPageKey, NavigationItemViewModel>
        {
            [AppPageKey.Dashboard] = new(AppPageKey.Dashboard, UiStrings.Nav_Dashboard),
            [AppPageKey.Chat] = new(AppPageKey.Chat, UiStrings.Nav_Chat),
            [AppPageKey.DirectoryWorkspace] = new(AppPageKey.DirectoryWorkspace, UiStrings.Nav_DirectoryWorkspace),
            [AppPageKey.Attachments] = new(AppPageKey.Attachments, UiStrings.Nav_Attachments),
            [AppPageKey.Evidence] = new(AppPageKey.Evidence, UiStrings.Nav_Evidence),
            [AppPageKey.Recommendations] = new(AppPageKey.Recommendations, UiStrings.Nav_Recommendations),
            [AppPageKey.ToolLog] = new(AppPageKey.ToolLog, UiStrings.Nav_ToolLog),
            [AppPageKey.Diagnostics] = new(AppPageKey.Diagnostics, UiStrings.Nav_Diagnostics),
            [AppPageKey.Settings] = new(AppPageKey.Settings, UiStrings.Nav_Settings)
        };

        foreach (var pageKey in visiblePages)
        {
            if (allItems.TryGetValue(pageKey, out var item))
            {
                NavigationItems.Add(item);
            }
        }

        // Navigate to first visible page
        if (visiblePages.Count > 0)
        {
            _navigationService.Navigate(visiblePages[0]);
        }

        UpdateSelection();
    }

    private void UpdateIdentityBlock()
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            CurrentDisplayName = string.Empty;
            CurrentRole = string.Empty;
            CurrentSiteContext = string.Empty;
            CurrentTokenStatus = string.Empty;
            CurrentAiStatus = string.Empty;
            IsRootUser = false;
            return;
        }

        CurrentDisplayName = session.DisplayName;
        CurrentRole = session.Role ?? string.Empty;
        CurrentSiteContext = session.SiteContextSummary ?? string.Empty;
        CurrentTokenStatus = FormatTokenStatus(session.TokenStatus);
        IsRootUser = session.IsRoot;

        _aiVisibilityResolver.Refresh(_settingsService.LoadAsync().Result.Value ?? Domain.Settings.AppSettings.CreateDefault());
        CurrentAiStatus = _aiVisibilityResolver.CanSeeAiFeatures() ? "AI: доступен" : "AI: скрыт";
    }

    private static string FormatTokenStatus(TokenStatus status)
    {
        return status switch
        {
            TokenStatus.Valid => "Токен: OK",
            TokenStatus.Denied => "Токен: отклонён",
            TokenStatus.Invalid => "Токен: недействителен",
            TokenStatus.Error => "Токен: ошибка",
            _ => "Токен: неизвестен"
        };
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

    [RelayCommand]
    private async Task LogoutAsync()
    {
        var result = await _logoutService.LogoutAsync();
        if (result.IsSuccess)
        {
            // Return to login — for now we just close the shell
            // The app bootstrap layer will handle showing login again
            System.Windows.Application.Current.Shutdown(0);
        }
    }

    [RelayCommand]
    private void StopOperation()
    {
        // Placeholder for STOP logic — shell contract is prepared
        CanStop = false;
        BatchStateSummary = "Остановлено";
    }

    private void UpdateSelection()
    {
        foreach (var item in NavigationItems)
        {
            item.IsSelected = item.PageKey == _navigationService.CurrentPageKey;
        }
    }
}
