using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using FluentValidation;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;
using WarehouseAIWorkstation.Shared.Logging;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

public sealed partial class SettingsPageViewModel : PageViewModelBase
{
    private const string ModelCatalogHint = "Нажмите \"Обновить список моделей\", когда будут указаны provider, Base URL и API key.";

    private readonly IAiModelCatalogService _aiModelCatalogService;
    private readonly ISettingsService _settingsService;
    private readonly IValidator<AppSettings> _validator;
    private readonly StatusBarViewModel _statusBarViewModel;
    private readonly NotificationCenterViewModel _notificationCenterViewModel;
    private readonly ILogger<SettingsPageViewModel> _logger;

    public SettingsPageViewModel(
        IAiModelCatalogService aiModelCatalogService,
        ISettingsService settingsService,
        IValidator<AppSettings> validator,
        StatusBarViewModel statusBarViewModel,
        ILogger<SettingsPageViewModel> logger,
        NotificationCenterViewModel notificationCenterViewModel) : base("Настройки")
    {
        _aiModelCatalogService = aiModelCatalogService;
        _settingsService = settingsService;
        _validator = validator;
        _statusBarViewModel = statusBarViewModel;
        _logger = logger;
        _notificationCenterViewModel = notificationCenterViewModel;

        AvailableAiModels = new ObservableCollection<string>();
        ModelCatalogStatus = ModelCatalogHint;

        _ = ReloadAsync();
    }

    public string SyncBaseUrl { get; set; } = string.Empty;
    public int RequestTimeoutSeconds { get; set; } = 30;
    public string HumanUserToken { get; set; } = string.Empty;
    public string AiProviderType { get; set; } = string.Empty;
    public string AiBaseUrl { get; set; } = string.Empty;
    public string AiApiKey { get; set; } = string.Empty;
    public string AiModel { get; set; } = string.Empty;
    public double AiTemperature { get; set; } = 0.2;
    public int AiMaxTokens { get; set; } = 4096;
    public string AiSyncUserToken { get; set; } = string.Empty;
    public string AiSyncDeviceToken { get; set; } = string.Empty;
    public int MaxToolCallsPerRequest { get; set; } = 8;
    public int MaxPagesToRead { get; set; } = 25;
    public bool EnableAttachments { get; set; } = true;
    public bool EnableImageAnalysis { get; set; } = true;
    public bool EnableOperationSuggestions { get; set; }
    public bool EnableDraftSuggestions { get; set; } = true;
    public int DefaultContextWindowTokens { get; set; } = 128000;
    public int ContextWarningThresholdPercent { get; set; } = 75;
    public int ContextCriticalThresholdPercent { get; set; } = 90;
    public bool EnableTimeContextInjection { get; set; } = true;
    public string TimeZoneId { get; set; } = TimeZoneInfo.Local.Id;
    public string TimestampFormat { get; set; } = "[dd.MM.yyyy | dddd | HH:mm]";
    public string PreferredPdfHandlingMode { get; set; } = "Hybrid";
    public bool EnableVisionRouting { get; set; } = true;

    public bool HasHumanUserToken { get; private set; }
    public bool HasAiApiKey { get; private set; }
    public bool HasAiSyncUserToken { get; private set; }
    public bool HasAiSyncDeviceToken { get; private set; }
    public ObservableCollection<string> AvailableAiModels { get; }

    private bool _isModelCatalogLoading;
    public bool IsModelCatalogLoading
    {
        get => _isModelCatalogLoading;
        private set
        {
            if (!SetProperty(ref _isModelCatalogLoading, value))
            {
                return;
            }

            OnPropertyChanged(nameof(ModelCatalogButtonText));
            LoadAiModelsCommand.NotifyCanExecuteChanged();
        }
    }

    private string _modelCatalogStatus = string.Empty;
    public string ModelCatalogStatus
    {
        get => _modelCatalogStatus;
        private set => SetProperty(ref _modelCatalogStatus, value);
    }

    public string ModelCatalogButtonText => IsModelCatalogLoading ? "Загрузка списка..." : "Обновить список моделей";

    private string _validationSummary = string.Empty;
    public string ValidationSummary
    {
        get => _validationSummary;
        private set => SetProperty(ref _validationSummary, value);
    }

    [RelayCommand]
    private Task SaveAsync() => ExecuteAsync(async () =>
    {
        var settings = BuildSettings();
        var secrets = BuildSecrets();
        _logger.LogInformation(
            "Settings save requested. SyncBaseUrl={SyncBaseUrl}, AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, AiModel={AiModel}, HumanUserToken={HumanUserToken}, AiApiKey={AiApiKey}, AiSyncUserToken={AiSyncUserToken}, AiSyncDeviceToken={AiSyncDeviceToken}",
            settings.SyncBaseUrl,
            settings.AiProviderType,
            settings.AiBaseUrl,
            settings.AiModel,
            LogSanitizer.SecretPresence(secrets.HumanUserToken),
            LogSanitizer.SecretPresence(secrets.AiApiKey),
            LogSanitizer.SecretPresence(secrets.AiSyncUserToken),
            LogSanitizer.SecretPresence(secrets.AiSyncDeviceToken));
        var validationResult = await _validator.ValidateAsync(settings);

        if (!validationResult.IsValid)
        {
            _logger.LogWarning("Settings validation failed. ErrorCount={ErrorCount}", validationResult.Errors.Count);
            ValidationSummary = string.Join(Environment.NewLine, validationResult.Errors.Select(error => error.ErrorMessage));
            State = PageState.Error;
            ErrorText = "Настройки не прошли валидацию.";
            _statusBarViewModel.SetFooter("Ошибка валидации настроек");
            return;
        }

        var saveResult = await _settingsService.SaveAsync(settings, secrets);
        if (!saveResult.IsSuccess)
        {
            _logger.LogWarning("Settings save failed. ErrorCode={ErrorCode}, Error={Error}", saveResult.ErrorCode, saveResult.Error);
            State = PageState.Error;
            ErrorText = saveResult.Error ?? "Не удалось сохранить настройки.";
            _statusBarViewModel.SetFooter("Ошибка сохранения настроек");
            return;
        }

        EnsureModelOption(AiModel);

        _statusBarViewModel.ApplySettings(settings);
        _statusBarViewModel.SetFooter("Настройки сохранены");
        _notificationCenterViewModel.Push("Настройки сохранены");

        _logger.LogInformation("Settings saved successfully. AiProviderType={AiProviderType}, AiModel={AiModel}", settings.AiProviderType, settings.AiModel);
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;

        ClearSecretInputs();
        UpdateSecretFlags(secrets, preserveExisting: true);
    });

    [RelayCommand]
    private Task ReloadAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Settings reload requested.");
        var settingsResult = await _settingsService.LoadAsync();
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("Settings reload failed. ErrorCode={ErrorCode}, Error={Error}", settingsResult.ErrorCode, settingsResult.Error);
            State = PageState.Error;
            ErrorText = settingsResult.Error ?? "Не удалось загрузить настройки.";
            return;
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            _logger.LogWarning("Settings secrets reload failed. ErrorCode={ErrorCode}, Error={Error}", secretsResult.ErrorCode, secretsResult.Error);
            State = PageState.Error;
            ErrorText = secretsResult.Error ?? "Не удалось загрузить секреты.";
            return;
        }

        ApplySettings(settingsResult.Value);
        ApplySecrets(secretsResult.Value);
        _statusBarViewModel.ApplySettings(settingsResult.Value);
        _statusBarViewModel.SetFooter("Настройки загружены");
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;
        _logger.LogInformation(
            "Settings reloaded. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, AiModel={AiModel}, HumanUserToken={HumanUserToken}, AiApiKey={AiApiKey}, AiSyncUserToken={AiSyncUserToken}, AiSyncDeviceToken={AiSyncDeviceToken}",
            settingsResult.Value.AiProviderType,
            settingsResult.Value.AiBaseUrl,
            settingsResult.Value.AiModel,
            LogSanitizer.SecretPresence(secretsResult.Value.HumanUserToken),
            LogSanitizer.SecretPresence(secretsResult.Value.AiApiKey),
            LogSanitizer.SecretPresence(secretsResult.Value.AiSyncUserToken),
            LogSanitizer.SecretPresence(secretsResult.Value.AiSyncDeviceToken));
    });

    [RelayCommand]
    private Task ResetToDefaultsAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Settings reset to defaults requested.");
        var resetResult = await _settingsService.ResetToDefaultsAsync();
        if (!resetResult.IsSuccess || resetResult.Value is null)
        {
            _logger.LogWarning("Settings reset to defaults failed. ErrorCode={ErrorCode}, Error={Error}", resetResult.ErrorCode, resetResult.Error);
            State = PageState.Error;
            ErrorText = resetResult.Error ?? "Не удалось сбросить настройки.";
            return;
        }

        ApplySettings(resetResult.Value);
        ClearSecretInputs();
        _statusBarViewModel.ApplySettings(resetResult.Value);
        _statusBarViewModel.SetFooter("Настройки сброшены");
        _notificationCenterViewModel.Push("Настройки сброшены к значениям по умолчанию");
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;
        _logger.LogInformation("Settings reset to defaults completed.");
    });

    [RelayCommand(CanExecute = nameof(CanLoadAiModels))]
    private async Task LoadAiModelsAsync()
    {
        IsModelCatalogLoading = true;
        _logger.LogInformation("AI model catalog load requested. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, CurrentModel={AiModel}", AiProviderType, AiBaseUrl, AiModel);
        ModelCatalogStatus = "Загружаю список моделей у провайдера...";

        try
        {
            var apiKey = await ResolveAiApiKeyAsync();
            var modelsResult = await _aiModelCatalogService.GetAvailableModelsAsync(AiProviderType, AiBaseUrl, apiKey);

            if (!modelsResult.IsSuccess || modelsResult.Value is null)
            {
                _logger.LogWarning("AI model catalog load failed. ErrorCode={ErrorCode}, Error={Error}", modelsResult.ErrorCode, modelsResult.Error);
                ModelCatalogStatus = modelsResult.Error ?? "Не удалось загрузить список моделей.";
                _statusBarViewModel.SetFooter("Список моделей AI не загружен");
                return;
            }

            ReplaceModelOptions(modelsResult.Value);

            if (string.IsNullOrWhiteSpace(AiModel) && AvailableAiModels.Count > 0)
            {
                AiModel = AvailableAiModels[0];
            }

            EnsureModelOption(AiModel);
            OnPropertyChanged(nameof(AiModel));
            _logger.LogInformation("AI model catalog loaded. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, ModelCount={ModelCount}, SelectedModel={SelectedModel}", AiProviderType, AiBaseUrl, AvailableAiModels.Count, AiModel);

            ModelCatalogStatus = $"Получено моделей: {AvailableAiModels.Count}.";
            _statusBarViewModel.SetFooter("Список моделей AI обновлен");
            _notificationCenterViewModel.Push($"Список моделей AI обновлен: {AvailableAiModels.Count}");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "AI model catalog load crashed. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}", AiProviderType, AiBaseUrl);
            ModelCatalogStatus = $"Ошибка загрузки списка моделей: {exception.Message}";
            _statusBarViewModel.SetFooter("Ошибка загрузки списка моделей AI");
        }
        finally
        {
            IsModelCatalogLoading = false;
        }
    }

    private bool CanLoadAiModels() => !IsModelCatalogLoading;

    private async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            State = PageState.Loading;
            ErrorText = string.Empty;
            await action();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Settings page action failed.");
            State = PageState.Error;
            ErrorText = exception.Message;
            _statusBarViewModel.SetFooter("Ошибка страницы настроек");
        }
    }

    private AppSettings BuildSettings()
    {
        return new AppSettings
        {
            SyncBaseUrl = SyncBaseUrl,
            RequestTimeoutSeconds = RequestTimeoutSeconds,
            AiProviderType = AiProviderType,
            AiBaseUrl = AiBaseUrl,
            AiModel = AiModel,
            AiTemperature = AiTemperature,
            AiMaxTokens = AiMaxTokens,
            MaxToolCallsPerRequest = MaxToolCallsPerRequest,
            MaxPagesToRead = MaxPagesToRead,
            EnableAttachments = EnableAttachments,
            EnableImageAnalysis = EnableImageAnalysis,
            EnableOperationSuggestions = EnableOperationSuggestions,
            EnableDraftSuggestions = EnableDraftSuggestions,
            DefaultContextWindowTokens = DefaultContextWindowTokens,
            ContextWarningThresholdPercent = ContextWarningThresholdPercent,
            ContextCriticalThresholdPercent = ContextCriticalThresholdPercent,
            EnableTimeContextInjection = EnableTimeContextInjection,
            TimeZoneId = TimeZoneId,
            TimestampFormat = TimestampFormat,
            PreferredPdfHandlingMode = PreferredPdfHandlingMode,
            EnableVisionRouting = EnableVisionRouting
        };
    }

    private SecretSettings BuildSecrets()
    {
        return new SecretSettings
        {
            HumanUserToken = HumanUserToken,
            AiApiKey = AiApiKey,
            AiSyncUserToken = AiSyncUserToken,
            AiSyncDeviceToken = AiSyncDeviceToken
        };
    }

    private void ApplySettings(AppSettings settings)
    {
        SyncBaseUrl = settings.SyncBaseUrl;
        RequestTimeoutSeconds = settings.RequestTimeoutSeconds;
        AiProviderType = settings.AiProviderType;
        AiBaseUrl = settings.AiBaseUrl;
        AiModel = settings.AiModel;
        AiTemperature = settings.AiTemperature;
        AiMaxTokens = settings.AiMaxTokens;
        MaxToolCallsPerRequest = settings.MaxToolCallsPerRequest;
        MaxPagesToRead = settings.MaxPagesToRead;
        EnableAttachments = settings.EnableAttachments;
        EnableImageAnalysis = settings.EnableImageAnalysis;
        EnableOperationSuggestions = settings.EnableOperationSuggestions;
        EnableDraftSuggestions = settings.EnableDraftSuggestions;
        DefaultContextWindowTokens = settings.DefaultContextWindowTokens;
        ContextWarningThresholdPercent = settings.ContextWarningThresholdPercent;
        ContextCriticalThresholdPercent = settings.ContextCriticalThresholdPercent;
        EnableTimeContextInjection = settings.EnableTimeContextInjection;
        TimeZoneId = settings.TimeZoneId;
        TimestampFormat = settings.TimestampFormat;
        PreferredPdfHandlingMode = settings.PreferredPdfHandlingMode;
        EnableVisionRouting = settings.EnableVisionRouting;

        AvailableAiModels.Clear();
        EnsureModelOption(settings.AiModel);
        ModelCatalogStatus = ModelCatalogHint;

        OnPropertyChanged(string.Empty);
    }

    private void ApplySecrets(SecretSettings secrets)
    {
        ClearSecretInputs();
        UpdateSecretFlags(secrets, preserveExisting: false);
    }

    private void ClearSecretInputs()
    {
        HumanUserToken = string.Empty;
        AiApiKey = string.Empty;
        AiSyncUserToken = string.Empty;
        AiSyncDeviceToken = string.Empty;
        OnPropertyChanged(nameof(HumanUserToken));
        OnPropertyChanged(nameof(AiApiKey));
        OnPropertyChanged(nameof(AiSyncUserToken));
        OnPropertyChanged(nameof(AiSyncDeviceToken));
    }

    private void UpdateSecretFlags(SecretSettings secrets, bool preserveExisting)
    {
        HasHumanUserToken = preserveExisting ? HasHumanUserToken || !string.IsNullOrWhiteSpace(secrets.HumanUserToken) : !string.IsNullOrWhiteSpace(secrets.HumanUserToken);
        HasAiApiKey = preserveExisting ? HasAiApiKey || !string.IsNullOrWhiteSpace(secrets.AiApiKey) : !string.IsNullOrWhiteSpace(secrets.AiApiKey);
        HasAiSyncUserToken = preserveExisting ? HasAiSyncUserToken || !string.IsNullOrWhiteSpace(secrets.AiSyncUserToken) : !string.IsNullOrWhiteSpace(secrets.AiSyncUserToken);
        HasAiSyncDeviceToken = preserveExisting ? HasAiSyncDeviceToken || !string.IsNullOrWhiteSpace(secrets.AiSyncDeviceToken) : !string.IsNullOrWhiteSpace(secrets.AiSyncDeviceToken);

        OnPropertyChanged(nameof(HasHumanUserToken));
        OnPropertyChanged(nameof(HasAiApiKey));
        OnPropertyChanged(nameof(HasAiSyncUserToken));
        OnPropertyChanged(nameof(HasAiSyncDeviceToken));
    }

    private async Task<string> ResolveAiApiKeyAsync()
    {
        if (!string.IsNullOrWhiteSpace(AiApiKey))
        {
            return AiApiKey;
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        return secretsResult.IsSuccess && secretsResult.Value is not null
            ? secretsResult.Value.AiApiKey
            : string.Empty;
    }

    private void ReplaceModelOptions(IEnumerable<string> modelIds)
    {
        AvailableAiModels.Clear();
        foreach (var modelId in modelIds)
        {
            AvailableAiModels.Add(modelId);
        }
    }

    private void EnsureModelOption(string? modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            return;
        }

        if (AvailableAiModels.Any(existing => string.Equals(existing, modelId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        AvailableAiModels.Insert(0, modelId);
    }
}
