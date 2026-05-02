using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.ViewModels.AI;

/// <summary>
/// ViewModel for Full Run controls — Stage 6, FR-14.
/// Provides separate UI for scope, depth, budget preview, confirm, and cancel.
/// Full run does NOT start on Enter in chat input — it has explicit controls.
/// </summary>
public sealed partial class FullRunViewModel : ObservableObject
{
    private readonly IAiExecutionControlService _executionControlService;
    private readonly IAiDiagnosticsService _diagnosticsService;
    private readonly IAiVisibilityResolver _visibilityResolver;
    private readonly ILogger<FullRunViewModel> _logger;

    public FullRunViewModel(
        IAiExecutionControlService executionControlService,
        IAiDiagnosticsService diagnosticsService,
        IAiVisibilityResolver visibilityResolver,
        ILogger<FullRunViewModel> logger)
    {
        _executionControlService = executionControlService;
        _diagnosticsService = diagnosticsService;
        _visibilityResolver = visibilityResolver;
        _logger = logger;

        AvailableScopes = new ObservableCollection<string>
        {
            "Current Session",
            "All Sessions",
            "Directory Analysis",
            "Full System Scan"
        };

        AvailableDepths = new ObservableCollection<string>
        {
            "Quick Scan",
            "Standard Analysis",
            "Deep Analysis"
        };

        SelectedScope = AvailableScopes[0];
        SelectedDepth = AvailableDepths[1];
    }

    public ObservableCollection<string> AvailableScopes { get; }
    public ObservableCollection<string> AvailableDepths { get; }

    [ObservableProperty]
    private string _selectedScope;

    [ObservableProperty]
    private string _selectedDepth;

    [ObservableProperty]
    private int _maxSteps = 20;

    [ObservableProperty]
    private int _maxToolCalls = 100;

    [ObservableProperty]
    private int _maxDurationSeconds = 600;

    [ObservableProperty]
    private int _maxTokens = 16000;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _statusMessage = "Full Run ready to start";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _budgetPreview = string.Empty;

    [ObservableProperty]
    private bool _isConfirmDialogOpen;

    [ObservableProperty]
    private string _confirmDialogTitle = "Confirm Full Run";

    [ObservableProperty]
    private string _confirmDialogMessage = string.Empty;

    [ObservableProperty]
    private Guid? _currentExecutionSessionId;

    [ObservableProperty]
    private bool _isFullRunAvailable;

    partial void OnSelectedScopeChanged(string value)
    {
        UpdateBudgetPreview();
    }

    partial void OnSelectedDepthChanged(string value)
    {
        UpdateBudgetPreview();
    }

    partial void OnMaxStepsChanged(int value)
    {
        UpdateBudgetPreview();
    }

    partial void OnMaxToolCallsChanged(int value)
    {
        UpdateBudgetPreview();
    }

    partial void OnMaxTokensChanged(int value)
    {
        UpdateBudgetPreview();
    }

    private void UpdateBudgetPreview()
    {
        BudgetPreview = $"Steps: {MaxSteps}, Tool Calls: {MaxToolCalls}, " +
                        $"Duration: {TimeSpan.FromSeconds(MaxDurationSeconds):mm\\:ss}, " +
                        $"Tokens: {MaxTokens:N0}";
    }

    [RelayCommand]
    private void CheckAvailability(Guid chatSessionId)
    {
        IsFullRunAvailable = _visibilityResolver.CanUseFullRun();
        if (!IsFullRunAvailable)
        {
            ErrorMessage = _visibilityResolver.GetDisabledReason() ?? "Full Run is not available";
        }
    }

    [RelayCommand]
    private Task OpenConfirmDialogAsync()
    {
        if (!IsFullRunAvailable)
        {
            ErrorMessage = "Full Run is not available. Check AI settings.";
            return Task.CompletedTask;
        }

        ConfirmDialogTitle = "Confirm Full Run";
        ConfirmDialogMessage = $"""
            You are about to start a Full Run with the following parameters:

            Scope: {SelectedScope}
            Depth: {SelectedDepth}
            Budget: {BudgetPreview}

            This will perform multi-step analysis and may generate:
            - Problem list
            - Recommendations
            - Request drafts
            - Extended tool log

            The run will NOT perform any silent mutate or auto-approval.

            Do you want to proceed?
            """;

        IsConfirmDialogOpen = true;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task StartFullRunAsync(Guid chatSessionId)
    {
        if (!IsFullRunAvailable)
        {
            ErrorMessage = "Full Run is not available.";
            return;
        }

        try
        {
            IsRunning = true;
            StatusMessage = "Starting Full Run...";
            ErrorMessage = string.Empty;
            IsConfirmDialogOpen = false;

            var budget = new AiExecutionBudget
            {
                MaxSteps = MaxSteps,
                MaxToolCalls = MaxToolCalls,
                MaxDurationSeconds = MaxDurationSeconds,
                MaxTokens = MaxTokens
            };

            var result = await _executionControlService.StartAsync(
                chatSessionId,
                ChatMode.FullRun,
                budget);

            if (result.IsSuccess)
            {
                CurrentExecutionSessionId = result.Value;
                StatusMessage = $"Full Run started. Session: {result.Value:N}";
                _logger.LogInformation("Full Run started. SessionId={SessionId}, Scope={Scope}, Depth={Depth}", result.Value, SelectedScope, SelectedDepth);
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to start Full Run";
                StatusMessage = "Full Run start failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Full Run start failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Full Run start failed";
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand]
    private async Task CancelFullRunAsync()
    {
        if (CurrentExecutionSessionId == null || CurrentExecutionSessionId == Guid.Empty)
        {
            ErrorMessage = "No active Full Run to cancel.";
            return;
        }

        try
        {
            var result = await _executionControlService.CancelAsync(CurrentExecutionSessionId.Value);
            if (result.IsSuccess)
            {
                StatusMessage = "Full Run cancelled";
                CurrentExecutionSessionId = null;
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to cancel Full Run";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Full Run cancel failed");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void CloseConfirmDialog()
    {
        IsConfirmDialogOpen = false;
    }
}
