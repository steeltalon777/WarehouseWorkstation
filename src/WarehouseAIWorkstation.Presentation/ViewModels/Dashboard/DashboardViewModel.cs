using CommunityToolkit.Mvvm.ComponentModel;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Presentation.Resources;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Dashboard;

public sealed partial class DashboardViewModel : PageViewModelBase
{
    private readonly ICurrentSessionService _sessionService;
    private readonly IDiagnosticsService _diagnosticsService;
    private readonly IAiVisibilityResolver _aiVisibilityResolver;
    private readonly ISettingsService _settingsService;

    [ObservableProperty]
    private string _userDisplayName = string.Empty;

    [ObservableProperty]
    private string _userRole = string.Empty;

    [ObservableProperty]
    private string _tokenStatusText = string.Empty;

    [ObservableProperty]
    private string _syncStatusText = UiStrings.Dashboard_Connections;

    [ObservableProperty]
    private string _aiStatusText = string.Empty;

    [ObservableProperty]
    private string _lastActivityText = UiStrings.Dashboard_LastActivity;

    [ObservableProperty]
    private string _aiSummaryText = UiStrings.Dashboard_AiSummaries;

    [ObservableProperty]
    private bool _showAiSection = true;

    public DashboardViewModel(
        ICurrentSessionService sessionService,
        IDiagnosticsService diagnosticsService,
        IAiVisibilityResolver aiVisibilityResolver,
        ISettingsService settingsService) : base(UiStrings.Nav_Dashboard)
    {
        _sessionService = sessionService;
        _diagnosticsService = diagnosticsService;
        _aiVisibilityResolver = aiVisibilityResolver;
        _settingsService = settingsService;

        _sessionService.SessionChanged += OnSessionChanged;
        UpdateFromSession();
        State = PageState.Data;
    }

    private void OnSessionChanged()
    {
        System.Windows.Application.Current.Dispatcher.Invoke(UpdateFromSession);
    }

    private void UpdateFromSession()
    {
        var session = _sessionService.CurrentSession;
        if (session is null)
        {
            UserDisplayName = string.Empty;
            UserRole = string.Empty;
            TokenStatusText = string.Empty;
            SyncStatusText = "Нет сессии";
            AiStatusText = string.Empty;
            return;
        }

        UserDisplayName = session.DisplayName;
        UserRole = session.Role ?? string.Empty;
        TokenStatusText = session.TokenStatus switch
        {
            Domain.Users.TokenStatus.Valid => "Токен: OK",
            Domain.Users.TokenStatus.Denied => "Токен: отклонён",
            Domain.Users.TokenStatus.Invalid => "Токен: недействителен",
            Domain.Users.TokenStatus.Error => "Токен: ошибка",
            _ => "Токен: неизвестен"
        };

        SyncStatusText = $"Сайт: {session.SiteContextSummary ?? "не указан"}";

        var settings = _settingsService.LoadAsync().Result.Value;
        if (settings is not null)
        {
            _aiVisibilityResolver.Refresh(settings);
        }

        ShowAiSection = _aiVisibilityResolver.CanSeeAiFeatures();
        AiStatusText = ShowAiSection ? "AI: доступен" : "AI: скрыт";
        LastActivityText = $"Последний вход: {session.LoggedInAt:dd.MM.yyyy HH:mm}";
    }
}
