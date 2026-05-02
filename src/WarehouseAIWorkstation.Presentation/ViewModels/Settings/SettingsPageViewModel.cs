using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using FluentValidation;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Enums;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels.Shell;
using WarehouseAIWorkstation.Shared.Logging;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Settings;

public sealed partial class SettingsPageViewModel : PageViewModelBase
{
    private readonly IAiModelCatalogService _aiModelCatalogService;
    private readonly ISettingsService _settingsService;
    private readonly IBootstrapWizardLauncher _bootstrapWizardLauncher;
    private readonly IRootEligibilityResolver _rootEligibilityResolver;
    private readonly IServiceProvider _serviceProvider;
    private readonly IValidator<AppSettings> _validator;
    private readonly StatusBarViewModel _statusBarViewModel;
    private readonly NotificationCenterViewModel _notificationCenterViewModel;
    private readonly ILogger<SettingsPageViewModel> _logger;

    public SettingsPageViewModel(
        IAiModelCatalogService aiModelCatalogService,
        ISettingsService settingsService,
        IBootstrapWizardLauncher bootstrapWizardLauncher,
        IRootEligibilityResolver rootEligibilityResolver,
        IServiceProvider serviceProvider,
        IValidator<AppSettings> validator,
        StatusBarViewModel statusBarViewModel,
        ILogger<SettingsPageViewModel> logger,
        NotificationCenterViewModel notificationCenterViewModel) : base(UiStrings.Settings_Title)
    {
        _aiModelCatalogService = aiModelCatalogService;
        _settingsService = settingsService;
        _bootstrapWizardLauncher = bootstrapWizardLauncher;
        _rootEligibilityResolver = rootEligibilityResolver;
        _serviceProvider = serviceProvider;
        _validator = validator;
        _statusBarViewModel = statusBarViewModel;
        _logger = logger;
        _notificationCenterViewModel = notificationCenterViewModel;

        AvailableAiModels = new ObservableCollection<string>();
        ModelCatalogStatus = UiStrings.Settings_LoadModelsHint;
        BootstrapStateSummary = UiStrings.Settings_BootstrapNotCompleted;
        BootstrapCompletedAtSummary = UiStrings.Dash;
        BootstrapRootIdentitySummary = UiStrings.Dash;
        RootEligibilitySummary = UiStrings.Settings_RootEligibilityUnknown;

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
    public bool AiEnableStreaming { get; set; } = false;

    public bool HasHumanUserToken { get; private set; }
    public bool HasAiApiKey { get; private set; }
    public bool HasAiSyncUserToken { get; private set; }
    public bool HasAiSyncDeviceToken { get; private set; }
    public bool IsHumanUserTokenVisible { get; set; }
    public bool IsAiApiKeyVisible { get; set; }
    public bool IsAiSyncUserTokenVisible { get; set; }
    public bool IsAiSyncDeviceTokenVisible { get; set; }
    public ObservableCollection<string> AvailableAiModels { get; }

    private bool _isBootstrapCompleted;
    public bool IsBootstrapCompleted
    {
        get => _isBootstrapCompleted;
        private set
        {
            if (!SetProperty(ref _isBootstrapCompleted, value))
            {
                return;
            }

            RunRootSetupCommand.NotifyCanExecuteChanged();
        }
    }

    private RootEligibilityState _rootEligibilityState = RootEligibilityState.Unknown;
    public RootEligibilityState RootEligibilityState
    {
        get => _rootEligibilityState;
        private set
        {
            if (!SetProperty(ref _rootEligibilityState, value))
            {
                return;
            }

            RunRootSetupCommand.NotifyCanExecuteChanged();
            OnPropertyChanged(nameof(IsRootSetupAvailable));
        }
    }

    private string _rootEligibilitySummary = string.Empty;
    public string RootEligibilitySummary
    {
        get => _rootEligibilitySummary;
        private set => SetProperty(ref _rootEligibilitySummary, value);
    }

    public bool IsRootSetupAvailable => RootEligibilityState == RootEligibilityState.Allowed;

    private string _bootstrapStateSummary = string.Empty;
    public string BootstrapStateSummary
    {
        get => _bootstrapStateSummary;
        private set => SetProperty(ref _bootstrapStateSummary, value);
    }

    private string _bootstrapCompletedAtSummary = UiStrings.Dash;
    public string BootstrapCompletedAtSummary
    {
        get => _bootstrapCompletedAtSummary;
        private set => SetProperty(ref _bootstrapCompletedAtSummary, value);
    }

    private string _bootstrapRootIdentitySummary = UiStrings.Dash;
    public string BootstrapRootIdentitySummary
    {
        get => _bootstrapRootIdentitySummary;
        private set => SetProperty(ref _bootstrapRootIdentitySummary, value);
    }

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

    public string ModelCatalogButtonText => IsModelCatalogLoading ? UiStrings.Settings_LoadingModels : UiStrings.Settings_LoadModels;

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
            ErrorText = UiStrings.SettingsError_Validation;
            _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_ValidationFailed);
            return;
        }

        var saveResult = await _settingsService.SaveAsync(settings, secrets);
        if (!saveResult.IsSuccess)
        {
            _logger.LogWarning("Settings save failed. ErrorCode={ErrorCode}, Error={Error}", saveResult.ErrorCode, saveResult.Error);
            State = PageState.Error;
            ErrorText = saveResult.Error ?? UiStrings.SettingsError_Save;
            _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_SaveError);
            return;
        }

        EnsureModelOption(AiModel);

        _statusBarViewModel.ApplySettings(settings);
        _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_Saved);
        _notificationCenterViewModel.Push(UiStrings.Notification_SettingsSaved);

        _logger.LogInformation("Settings saved successfully. AiProviderType={AiProviderType}, AiModel={AiModel}", settings.AiProviderType, settings.AiModel);
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;

        ClearSecretInputs();
        UpdateSecretFlags(secrets, preserveExisting: true);
    });

    [RelayCommand]
    private Task ReloadAsync() => ExecuteAsync(LoadCurrentSettingsAsync);

    [RelayCommand]
    private Task ResetToDefaultsAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Settings reset to defaults requested.");
        var resetResult = await _settingsService.ResetToDefaultsAsync();
        if (!resetResult.IsSuccess || resetResult.Value is null)
        {
            _logger.LogWarning("Settings reset to defaults failed. ErrorCode={ErrorCode}, Error={Error}", resetResult.ErrorCode, resetResult.Error);
            State = PageState.Error;
            ErrorText = resetResult.Error ?? UiStrings.SettingsError_Reset;
            return;
        }

        ApplySettings(resetResult.Value);
        ClearSecretInputs();
        _statusBarViewModel.ApplySettings(resetResult.Value);
        _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_Reset);
        _notificationCenterViewModel.Push(UiStrings.Notification_SettingsReset);
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;
        _logger.LogInformation("Settings reset to defaults completed.");
    });

    [RelayCommand(CanExecute = nameof(CanRunRootSetup))]
    private Task RunRootSetupAsync() => ExecuteAsync(async () =>
    {
        _logger.LogInformation("Root setup restart requested from settings page.");
        var completed = await _bootstrapWizardLauncher.LaunchAsync(true);
        if (!completed)
        {
            _statusBarViewModel.SetFooter(UiStrings.Settings_RootSetupCancelled);
            State = PageState.Data;
            ErrorText = string.Empty;
            return;
        }

        await LoadCurrentSettingsAsync();
        _statusBarViewModel.SetFooter(UiStrings.Settings_RootSetupCompleted);
        _notificationCenterViewModel.Push(UiStrings.Settings_RootSetupCompleted);
    });

    [RelayCommand(CanExecute = nameof(CanLoadAiModels))]
    private async Task LoadAiModelsAsync()
    {
        IsModelCatalogLoading = true;
        _logger.LogInformation("AI model catalog load requested. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, CurrentModel={AiModel}", AiProviderType, AiBaseUrl, AiModel);
        ModelCatalogStatus = UiStrings.SettingsState_CatalogLoading;

        try
        {
            var apiKey = await ResolveAiApiKeyAsync();
            var modelsResult = await _aiModelCatalogService.GetAvailableModelsAsync(AiProviderType, AiBaseUrl, apiKey);

            if (!modelsResult.IsSuccess || modelsResult.Value is null)
            {
                _logger.LogWarning("AI model catalog load failed. ErrorCode={ErrorCode}, Error={Error}", modelsResult.ErrorCode, modelsResult.Error);
                ModelCatalogStatus = modelsResult.Error ?? UiStrings.SettingsError_Models;
                _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_CatalogNotLoaded);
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

            ModelCatalogStatus = string.Format(UiStrings.Settings_ModelsReceivedFmt, AvailableAiModels.Count);
            _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_CatalogUpdated);
            _notificationCenterViewModel.Push(string.Format(UiStrings.Notification_ModelsUpdatedFmt, AvailableAiModels.Count));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "AI model catalog load crashed. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}", AiProviderType, AiBaseUrl);
            ModelCatalogStatus = string.Format(UiStrings.SettingsError_ModelsLoadFmt, exception.Message);
            _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_CatalogError);
        }
        finally
        {
            IsModelCatalogLoading = false;
        }
    }

    private bool CanRunRootSetup() => RootEligibilityState == RootEligibilityState.Allowed;

    [RelayCommand]
    private void OpenLocalUserManagement()
    {
        var vm = _serviceProvider.GetService(typeof(LocalUserManagementViewModel)) as LocalUserManagementViewModel;
        if (vm is null) return;

        var window = new System.Windows.Window
        {
            Title = "Управление локальными пользователями",
            Width = 650,
            Height = 600,
            WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner,
            Content = new Views.Settings.LocalUserManagementView { DataContext = vm }
        };

        var owner = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive && w != window);
        if (owner is not null) window.Owner = owner;

        _ = vm.InitializeAsync();
        window.ShowDialog();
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
            _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_PageError);
        }
    }

    private async Task LoadCurrentSettingsAsync()
    {
        _logger.LogInformation("Settings reload requested.");
        var settingsResult = await _settingsService.LoadAsync();
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("Settings reload failed. ErrorCode={ErrorCode}, Error={Error}", settingsResult.ErrorCode, settingsResult.Error);
            State = PageState.Error;
            ErrorText = settingsResult.Error ?? UiStrings.SettingsError_Load;
            return;
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            _logger.LogWarning("Settings secrets reload failed. ErrorCode={ErrorCode}, Error={Error}", secretsResult.ErrorCode, secretsResult.Error);
            State = PageState.Error;
            ErrorText = secretsResult.Error ?? UiStrings.SettingsError_Secrets;
            return;
        }

        ApplySettings(settingsResult.Value);
        ApplySecrets(secretsResult.Value);
        _statusBarViewModel.ApplySettings(settingsResult.Value);
        _statusBarViewModel.SetFooter(UiStrings.SettingsFeedback_Loaded);
        ValidationSummary = string.Empty;
        ErrorText = string.Empty;
        State = PageState.Data;

        await CheckRootEligibilityAsync();

        _logger.LogInformation(
            "Settings reloaded. AiProviderType={AiProviderType}, AiBaseUrl={AiBaseUrl}, AiModel={AiModel}, HumanUserToken={HumanUserToken}, AiApiKey={AiApiKey}, AiSyncUserToken={AiSyncUserToken}, AiSyncDeviceToken={AiSyncDeviceToken}, BootstrapState={BootstrapState}",
            settingsResult.Value.AiProviderType,
            settingsResult.Value.AiBaseUrl,
            settingsResult.Value.AiModel,
            LogSanitizer.SecretPresence(secretsResult.Value.HumanUserToken),
            LogSanitizer.SecretPresence(secretsResult.Value.AiApiKey),
            LogSanitizer.SecretPresence(secretsResult.Value.AiSyncUserToken),
            LogSanitizer.SecretPresence(secretsResult.Value.AiSyncDeviceToken),
            settingsResult.Value.BootstrapState);
    }

    private async Task CheckRootEligibilityAsync()
    {
        try
        {
            var eligibility = await _rootEligibilityResolver.ResolveAsync();
            RootEligibilityState = eligibility.State;
            RootEligibilitySummary = eligibility.State switch
            {
                RootEligibilityState.Allowed => UiStrings.Settings_RootEligibilityAllowed,
                RootEligibilityState.Denied => UiStrings.Settings_RootEligibilityDenied,
                RootEligibilityState.Error => UiStrings.Settings_RootEligibilityError,
                _ => eligibility.Reason ?? UiStrings.Settings_RootEligibilityUnknown
            };

            _logger.LogInformation(
                "Root eligibility check completed. State={State}, Reason={Reason}",
                eligibility.State,
                eligibility.Reason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Root eligibility check failed with exception.");
            RootEligibilityState = RootEligibilityState.Error;
            RootEligibilitySummary = $"Ошибка проверки: {ex.Message}";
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
            EnableVisionRouting = EnableVisionRouting,
            AiEnableStreaming = AiEnableStreaming,
            BootstrapState = IsBootstrapCompleted ? BootstrapState.Completed : BootstrapState.NotCompleted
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
        AiEnableStreaming = settings.AiEnableStreaming;

        IsBootstrapCompleted = settings.BootstrapState == BootstrapState.Completed;
        BootstrapStateSummary = IsBootstrapCompleted ? UiStrings.Settings_BootstrapCompleted : UiStrings.Settings_BootstrapNotCompleted;
        BootstrapCompletedAtSummary = settings.BootstrapCompletedAt?.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss") ?? UiStrings.Dash;
        BootstrapRootIdentitySummary = string.IsNullOrWhiteSpace(settings.BootstrapRootUserIdentity)
            ? UiStrings.Dash
            : settings.BootstrapRootUserIdentity;

        AvailableAiModels.Clear();
        EnsureModelOption(settings.AiModel);
        ModelCatalogStatus = UiStrings.Settings_LoadModelsHint;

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
