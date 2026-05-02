using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Presentation.Resources;
using WarehouseAIWorkstation.Presentation.ViewModels;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Bootstrap;

public sealed partial class BootstrapWizardViewModel : ViewModelBase
{
    private readonly IBootstrapOrchestrationService _bootstrapOrchestrationService;
    private readonly ILogger<BootstrapWizardViewModel> _logger;
    private bool _isInitializing;
    private bool _isReBootstrap;
    private bool _isBusy;
    private bool _hasSuccessfulValidation;
    private string _syncServerUrl = string.Empty;
    private string _rootUserToken = string.Empty;
    private string _deviceToken = string.Empty;
    private bool _isRootTokenVisible;
    private bool _isDeviceTokenVisible;
    private string _currentStateText = UiStrings.Bootstrap_State_Editing;
    private string _generalMessage = string.Empty;

    public BootstrapWizardViewModel(
        IBootstrapOrchestrationService bootstrapOrchestrationService,
        ILogger<BootstrapWizardViewModel> logger)
    {
        _bootstrapOrchestrationService = bootstrapOrchestrationService;
        _logger = logger;

        StepStatuses =
        [
            new BootstrapStepStatusViewModel(BootstrapStepNames.LocalValidation, UiStrings.Bootstrap_Step_LocalValidation),
            new BootstrapStepStatusViewModel(BootstrapStepNames.ServerHealth, UiStrings.Bootstrap_Step_ServerHealth),
            new BootstrapStepStatusViewModel(BootstrapStepNames.ServerReady, UiStrings.Bootstrap_Step_ServerReady),
            new BootstrapStepStatusViewModel(BootstrapStepNames.RootToken, UiStrings.Bootstrap_Step_RootToken),
            new BootstrapStepStatusViewModel(BootstrapStepNames.DeviceToken, UiStrings.Bootstrap_Step_DeviceToken),
            new BootstrapStepStatusViewModel(BootstrapStepNames.SavePreparedConfig, UiStrings.Bootstrap_Step_SavePreparedConfig),
            new BootstrapStepStatusViewModel(BootstrapStepNames.BootstrapSync, UiStrings.Bootstrap_Step_BootstrapSync),
            new BootstrapStepStatusViewModel(BootstrapStepNames.CompleteState, UiStrings.Bootstrap_Step_CompleteState)
        ];
    }

    public event Action<bool>? CloseRequested;

    public ObservableCollection<BootstrapStepStatusViewModel> StepStatuses { get; }

    public bool IsReBootstrap
    {
        get => _isReBootstrap;
        private set
        {
            if (!SetProperty(ref _isReBootstrap, value))
            {
                return;
            }

            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(RunButtonText));
        }
    }

    public string Title => IsReBootstrap ? UiStrings.Bootstrap_Title_ReBootstrap : UiStrings.Bootstrap_Title_FirstRun;

    public string Subtitle => IsReBootstrap ? UiStrings.Bootstrap_Subtitle_ReBootstrap : UiStrings.Bootstrap_Subtitle_FirstRun;

    public string RunButtonText => IsReBootstrap ? UiStrings.Bootstrap_RunReBootstrap : UiStrings.Bootstrap_Run;

    public string SyncServerUrl
    {
        get => _syncServerUrl;
        set
        {
            if (!SetProperty(ref _syncServerUrl, value))
            {
                return;
            }

            InvalidateValidation();
        }
    }

    public string RootUserToken
    {
        get => _rootUserToken;
        set
        {
            if (!SetProperty(ref _rootUserToken, value))
            {
                return;
            }

            InvalidateValidation();
        }
    }

    public string DeviceToken
    {
        get => _deviceToken;
        set
        {
            if (!SetProperty(ref _deviceToken, value))
            {
                return;
            }

            InvalidateValidation();
        }
    }

    public bool IsRootTokenVisible
    {
        get => _isRootTokenVisible;
        set => SetProperty(ref _isRootTokenVisible, value);
    }

    public bool IsDeviceTokenVisible
    {
        get => _isDeviceTokenVisible;
        set => SetProperty(ref _isDeviceTokenVisible, value);
    }

    public string CurrentStateText
    {
        get => _currentStateText;
        private set => SetProperty(ref _currentStateText, value);
    }

    public string GeneralMessage
    {
        get => _generalMessage;
        private set => SetProperty(ref _generalMessage, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
            {
                return;
            }

            ValidateCommand.NotifyCanExecuteChanged();
            RunBootstrapCommand.NotifyCanExecuteChanged();
            CancelCommand.NotifyCanExecuteChanged();
        }
    }

    public bool HasSuccessfulValidation
    {
        get => _hasSuccessfulValidation;
        private set
        {
            if (!SetProperty(ref _hasSuccessfulValidation, value))
            {
                return;
            }

            RunBootstrapCommand.NotifyCanExecuteChanged();
        }
    }

    public void Initialize(bool isReBootstrap, string syncServerUrl, string rootUserToken, string deviceToken)
    {
        _isInitializing = true;
        try
        {
            IsReBootstrap = isReBootstrap;
            SyncServerUrl = syncServerUrl;
            RootUserToken = rootUserToken;
            DeviceToken = deviceToken;
            GeneralMessage = string.Empty;
            CurrentStateText = UiStrings.Bootstrap_State_Editing;
            HasSuccessfulValidation = false;
            ResetStepStatuses();
        }
        finally
        {
            _isInitializing = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanValidate))]
    private async Task ValidateAsync()
    {
        await ExecuteAsync(async progress =>
        {
            _logger.LogInformation("Bootstrap validation requested. ReBootstrap={IsReBootstrap}", IsReBootstrap);
            var result = await _bootstrapOrchestrationService.ValidateBootstrapAsync(SyncServerUrl, RootUserToken, DeviceToken, progress);
            ApplyResult(result);
            HasSuccessfulValidation = result.IsSuccess;
            if (result.IsSuccess)
            {
                GeneralMessage = UiStrings.Bootstrap_Ready;
            }
        });
    }

    [RelayCommand(CanExecute = nameof(CanRunBootstrap))]
    private async Task RunBootstrapAsync()
    {
        await ExecuteAsync(async progress =>
        {
            _logger.LogInformation("Bootstrap execution requested. ReBootstrap={IsReBootstrap}", IsReBootstrap);
            var result = IsReBootstrap
                ? await _bootstrapOrchestrationService.ExecuteReBootstrapAsync(SyncServerUrl, RootUserToken, DeviceToken, progress)
                : await _bootstrapOrchestrationService.ExecuteBootstrapAsync(SyncServerUrl, RootUserToken, DeviceToken, progress);

            ApplyResult(result);
            HasSuccessfulValidation = result.IsSuccess;
            if (!result.IsSuccess)
            {
                return;
            }

            GeneralMessage = UiStrings.Bootstrap_Success;
            CloseRequested?.Invoke(true);
        });
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        _logger.LogInformation("Bootstrap wizard cancelled. ReBootstrap={IsReBootstrap}", IsReBootstrap);
        CloseRequested?.Invoke(false);
    }

    private bool CanValidate() => !IsBusy;

    private bool CanRunBootstrap() => !IsBusy && HasSuccessfulValidation;

    private bool CanCancel() => !IsBusy;

    private async Task ExecuteAsync(Func<IProgress<BootstrapAttemptState>, Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ResetExecutionOnlySteps();
            GeneralMessage = string.Empty;

            var progress = new Progress<BootstrapAttemptState>(state => CurrentStateText = MapState(state));
            await action(progress);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Bootstrap wizard action failed. ReBootstrap={IsReBootstrap}", IsReBootstrap);
            CurrentStateText = UiStrings.Bootstrap_State_Failed;
            GeneralMessage = exception.Message;
            HasSuccessfulValidation = false;
        }
        finally
        {
            IsBusy = false;
            if (string.IsNullOrWhiteSpace(GeneralMessage) && !HasSuccessfulValidation)
            {
                CurrentStateText = UiStrings.Bootstrap_State_Editing;
            }
        }
    }

    private void ApplyResult(BootstrapResult result)
    {
        ResetStepStatuses();
        foreach (var step in result.StepResults)
        {
            var target = StepStatuses.FirstOrDefault(item => string.Equals(item.StepName, step.StepName, StringComparison.Ordinal));
            if (target is null)
            {
                continue;
            }

            if (step.IsSuccess)
            {
                target.ApplySuccess();
            }
            else
            {
                target.ApplyFailure(step.ErrorMessage);
            }
        }

        if (!result.IsSuccess)
        {
            GeneralMessage = result.ErrorMessage ?? UiStrings.Bootstrap_State_Failed;
            CurrentStateText = UiStrings.Bootstrap_State_Failed;
        }
    }

    private void InvalidateValidation()
    {
        if (_isInitializing)
        {
            return;
        }

        HasSuccessfulValidation = false;
        CurrentStateText = UiStrings.Bootstrap_State_Editing;
        GeneralMessage = string.Empty;
        ResetStepStatuses();
    }

    private void ResetStepStatuses()
    {
        foreach (var step in StepStatuses)
        {
            step.Reset();
        }
    }

    private void ResetExecutionOnlySteps()
    {
        foreach (var step in StepStatuses.Where(item =>
                     string.Equals(item.StepName, BootstrapStepNames.SavePreparedConfig, StringComparison.Ordinal)
                     || string.Equals(item.StepName, BootstrapStepNames.BootstrapSync, StringComparison.Ordinal)
                     || string.Equals(item.StepName, BootstrapStepNames.CompleteState, StringComparison.Ordinal)))
        {
            step.Reset();
        }
    }

    private static string MapState(BootstrapAttemptState state)
    {
        return state switch
        {
            BootstrapAttemptState.Idle => UiStrings.Bootstrap_State_Editing,
            BootstrapAttemptState.Editing => UiStrings.Bootstrap_State_Editing,
            BootstrapAttemptState.Validating => UiStrings.Bootstrap_State_Validating,
            BootstrapAttemptState.CheckingServer => UiStrings.Bootstrap_State_CheckingServer,
            BootstrapAttemptState.CheckingRootToken => UiStrings.Bootstrap_State_CheckingRootToken,
            BootstrapAttemptState.CheckingDeviceToken => UiStrings.Bootstrap_State_CheckingDeviceToken,
            BootstrapAttemptState.Saving => UiStrings.Bootstrap_State_Saving,
            BootstrapAttemptState.Syncing => UiStrings.Bootstrap_State_Syncing,
            BootstrapAttemptState.Completed => UiStrings.Bootstrap_State_Completed,
            BootstrapAttemptState.Failed => UiStrings.Bootstrap_State_Failed,
            _ => UiStrings.Bootstrap_State_Editing
        };
    }
}
