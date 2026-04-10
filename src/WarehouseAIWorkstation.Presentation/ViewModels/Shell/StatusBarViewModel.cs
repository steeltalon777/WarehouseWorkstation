using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Integrations.Sync.Models;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Shell;

public sealed class StatusBarViewModel : ViewModelBase
{
    private string _syncServerUrl = "https://sync.local";
    public string SyncServerUrl
    {
        get => _syncServerUrl;
        private set => SetProperty(ref _syncServerUrl, value);
    }

    private string _syncStatus = "Sync: неизвестно";
    public string SyncStatus
    {
        get => _syncStatus;
        private set => SetProperty(ref _syncStatus, value);
    }

    private string _aiStatus = "AI: неизвестно";
    public string AiStatus
    {
        get => _aiStatus;
        private set => SetProperty(ref _aiStatus, value);
    }

    private string _modelName = "Модель: -";
    public string ModelName
    {
        get => _modelName;
        private set => SetProperty(ref _modelName, value);
    }

    private string _providerName = "Провайдер: -";
    public string ProviderName
    {
        get => _providerName;
        private set => SetProperty(ref _providerName, value);
    }

    private string _aiMode = "Режим: анализ";
    public string AiMode
    {
        get => _aiMode;
        private set => SetProperty(ref _aiMode, value);
    }

    private string _toolsStatus = "Identity: ожидание";
    public string ToolsStatus
    {
        get => _toolsStatus;
        private set => SetProperty(ref _toolsStatus, value);
    }

    private string _footerStatus = "Готово";
    public string FooterStatus
    {
        get => _footerStatus;
        private set => SetProperty(ref _footerStatus, value);
    }

    private string _modelProfileName = "Профиль: -";
    public string ModelProfileName
    {
        get => _modelProfileName;
        private set => SetProperty(ref _modelProfileName, value);
    }

    private string _contextWindowInfo = "Контекст: -";
    public string ContextWindowInfo
    {
        get => _contextWindowInfo;
        private set => SetProperty(ref _contextWindowInfo, value);
    }

    private string _timeContextShortLabel = "Время: -";
    public string TimeContextShortLabel
    {
        get => _timeContextShortLabel;
        private set => SetProperty(ref _timeContextShortLabel, value);
    }

    public void ApplySettings(AppSettings settings)
    {
        SyncServerUrl = settings.SyncBaseUrl;
        ModelName = $"Модель: {settings.AiModel}";
        ProviderName = $"Провайдер: {settings.AiProviderType}";
        AiMode = settings.EnableOperationSuggestions ? "Режим: анализ + подсказки" : "Режим: анализ";
    }

    public void ApplySyncStatus(SyncCheckResult result)
    {
        SyncStatus = $"Sync: {(result.IsAvailable ? "онлайн" : "ошибка")}";
    }

    public void ApplyAiStatus(AiProviderCheckResult result)
    {
        AiStatus = $"AI: {(result.IsAvailable ? "онлайн" : "ошибка")}";
    }

    public void ApplyIdentityStatus(SyncAuthIdentityResult result)
    {
        ToolsStatus = $"Identity: {(result.IsAuthorized ? "ok" : "warning")}";
    }

    public void ApplyDiagnostics(DiagnosticsSummary summary)
    {
        if (summary.SyncHealth is not null)
        {
            ApplySyncStatus(summary.SyncHealth);
        }

        if (summary.AiProvider is not null)
        {
            ApplyAiStatus(summary.AiProvider);
        }

        if (summary.AiIdentity is not null)
        {
            ApplyIdentityStatus(summary.AiIdentity);
        }

        FooterStatus = $"Диагностика обновлена: {DateTime.Now:HH:mm:ss}";
    }

    public void ApplyModelProfile(string profileName)
    {
        ModelProfileName = $"Профиль: {profileName}";
    }

    public void ApplyContextUsage(TokenEstimate estimate)
    {
        ContextWindowInfo = $"Контекст: {estimate.DisplayText}";
    }

    public void ApplyTimeContext(TimeContext timeContext)
    {
        TimeContextShortLabel = $"Время: {timeContext.FormattedTimestamp}";
    }

    public void SetFooter(string message)
    {
        FooterStatus = message;
    }
}
