using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.ViewModels.AI;

/// <summary>
/// Main ViewModel for the AI Workspace — Stage 6.
/// Manages execution sessions, recommendations, request drafts, tool log, and diagnostics.
/// Provides tabs for: Chat, Attachments, Evidence, Recommendations, Request Drafts, Tool Log, Diagnostics.
/// </summary>
public sealed partial class AiWorkspaceViewModel : ObservableObject
{
    private readonly IAiExecutionControlService _executionControlService;
    private readonly IAiRecommendationService _recommendationService;
    private readonly IAiRequestDraftService _requestDraftService;
    private readonly IAiToolLogService _toolLogService;
    private readonly IAiDiagnosticsService _diagnosticsService;
    private readonly IAiApprovalGuardService _approvalGuardService;
    private readonly IChatSessionStore _chatSessionStore;
    private readonly ILogger<AiWorkspaceViewModel> _logger;

    // Current state
    private Guid? _currentChatSessionId;
    private Guid? _currentExecutionSessionId;

    public AiWorkspaceViewModel(
        IAiExecutionControlService executionControlService,
        IAiRecommendationService recommendationService,
        IAiRequestDraftService requestDraftService,
        IAiToolLogService toolLogService,
        IAiDiagnosticsService diagnosticsService,
        IAiApprovalGuardService approvalGuardService,
        IChatSessionStore chatSessionStore,
        ILogger<AiWorkspaceViewModel> logger)
    {
        _executionControlService = executionControlService;
        _recommendationService = recommendationService;
        _requestDraftService = requestDraftService;
        _toolLogService = toolLogService;
        _diagnosticsService = diagnosticsService;
        _approvalGuardService = approvalGuardService;
        _chatSessionStore = chatSessionStore;
        _logger = logger;

        // Initialize collections
        ExecutionSessions = new ObservableCollection<AiExecutionSession>();
        Recommendations = new ObservableCollection<AiRecommendation>();
        RequestDrafts = new ObservableCollection<AiRequestDraft>();
        ToolLogEntries = new ObservableCollection<AiToolLogEntry>();
        EvidenceItems = new ObservableCollection<AiEvidence>();

        AvailableModes = new ObservableCollection<ChatMode>(Enum.GetValues<ChatMode>());
        AvailableBudgetPresets = new ObservableCollection<AiBudgetPreset>
        {
            new() { Name = "Quick", Budget = AiExecutionBudget.Quick },
            new() { Name = "Standard", Budget = new AiExecutionBudget() },
            new() { Name = "Full", Budget = AiExecutionBudget.Full }
        };

        SelectedBudgetPreset = AvailableBudgetPresets[1]; // Standard by default
    }

    // Collections
    public ObservableCollection<AiExecutionSession> ExecutionSessions { get; }
    public ObservableCollection<AiRecommendation> Recommendations { get; }
    public ObservableCollection<AiRequestDraft> RequestDrafts { get; }
    public ObservableCollection<AiToolLogEntry> ToolLogEntries { get; }
    public ObservableCollection<AiEvidence> EvidenceItems { get; }

    // Mode and budget selection
    public ObservableCollection<ChatMode> AvailableModes { get; }
    public ObservableCollection<AiBudgetPreset> AvailableBudgetPresets { get; }

    [ObservableProperty]
    private ChatMode _selectedMode = ChatMode.GeneralAnalysis;

    [ObservableProperty]
    private AiBudgetPreset _selectedBudgetPreset;

    // Execution state
    [ObservableProperty]
    private AiExecutionStatus _executionStatus = AiExecutionStatus.Idle;

    [ObservableProperty]
    private string _executionStatusDisplay = "Idle";

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private int _stepsExecuted;

    [ObservableProperty]
    private int _toolCallsExecuted;

    [ObservableProperty]
    private int _tokensUsed;

    [ObservableProperty]
    private int _maxSteps = 10;

    [ObservableProperty]
    private int _maxToolCalls = 50;

    [ObservableProperty]
    private int _maxTokens = 8000;

    [ObservableProperty]
    private double _budgetUsagePercent;

    [ObservableProperty]
    private string _budgetSummary = "No active execution";

    [ObservableProperty]
    private string _statusMessage = "AI Workspace ready";

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isDiagnosticsVisible;

    [ObservableProperty]
    private AiDiagnosticsSnapshot? _currentDiagnostics;

    // Selected items for detail views
    [ObservableProperty]
    private AiExecutionSession? _selectedExecutionSession;

    [ObservableProperty]
    private AiRecommendation? _selectedRecommendation;

    [ObservableProperty]
    private AiRequestDraft? _selectedDraft;

    [ObservableProperty]
    private AiToolLogEntry? _selectedToolLogEntry;

    // Commands
    [RelayCommand]
    private async Task InitializeAsync()
    {
        try
        {
            StatusMessage = "Initializing AI Workspace...";
            await LoadRecentSessionsAsync();
            await LoadDiagnosticsAsync();
            StatusMessage = "AI Workspace initialized";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize AI Workspace");
            ErrorMessage = ex.Message;
            StatusMessage = "Initialization failed";
        }
    }

    [RelayCommand]
    private async Task StartExecutionAsync()
    {
        if (_currentChatSessionId == null || _currentChatSessionId == Guid.Empty)
        {
            ErrorMessage = "No active chat session. Please open or create a chat session first.";
            return;
        }

        try
        {
            IsRunning = true;
            ExecutionStatus = AiExecutionStatus.Running;
            ExecutionStatusDisplay = "Running";
            StatusMessage = "Starting execution...";
            ErrorMessage = string.Empty;

            var budget = SelectedBudgetPreset.Budget;
            var result = await _executionControlService.StartAsync(
                _currentChatSessionId.Value,
                SelectedMode,
                budget);

            if (result.IsSuccess)
            {
                _currentExecutionSessionId = result.Value;
                await LoadRecentSessionsAsync();
                StatusMessage = $"Execution started. Mode: {SelectedMode}";
                _logger.LogInformation("AI execution started. SessionId={SessionId}, Mode={Mode}", result.Value, SelectedMode);
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to start execution";
                StatusMessage = "Execution start failed";
                ExecutionStatus = AiExecutionStatus.Failed;
                ExecutionStatusDisplay = "Failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Execution start failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Execution start failed";
            ExecutionStatus = AiExecutionStatus.Failed;
            ExecutionStatusDisplay = "Failed";
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand]
    private async Task StopExecutionAsync()
    {
        if (_currentExecutionSessionId == null || _currentExecutionSessionId == Guid.Empty)
        {
            ErrorMessage = "No active execution session to stop.";
            return;
        }

        try
        {
            var result = await _executionControlService.StopAsync(_currentExecutionSessionId.Value);
            if (result.IsSuccess)
            {
                ExecutionStatus = AiExecutionStatus.StoppedByUser;
                ExecutionStatusDisplay = "Stopped";
                StatusMessage = "Execution stopped by user";
                await LoadRecentSessionsAsync();
                _logger.LogInformation("Execution stopped by user. SessionId={SessionId}", _currentExecutionSessionId);
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to stop execution";
                StatusMessage = "Stop failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stop execution failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Stop failed";
        }
    }

    [RelayCommand]
    private async Task CancelExecutionAsync()
    {
        if (_currentExecutionSessionId == null || _currentExecutionSessionId == Guid.Empty)
        {
            ErrorMessage = "No active execution session to cancel.";
            return;
        }

        try
        {
            var result = await _executionControlService.CancelAsync(_currentExecutionSessionId.Value);
            if (result.IsSuccess)
            {
                ExecutionStatus = AiExecutionStatus.Cancelled;
                ExecutionStatusDisplay = "Cancelled";
                StatusMessage = "Execution cancelled";
                await LoadRecentSessionsAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to cancel execution";
                StatusMessage = "Cancel failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cancel execution failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Cancel failed";
        }
    }

    [RelayCommand]
    private async Task RetryExecutionAsync()
    {
        if (_currentExecutionSessionId == null || _currentExecutionSessionId == Guid.Empty)
        {
            ErrorMessage = "No execution session to retry.";
            return;
        }

        try
        {
            IsRunning = true;
            var result = await _executionControlService.RetryAsync(_currentExecutionSessionId.Value);
            if (result.IsSuccess)
            {
                _currentExecutionSessionId = result.Value;
                ExecutionStatus = AiExecutionStatus.Running;
                ExecutionStatusDisplay = "Running (Retry)";
                StatusMessage = "Execution retried";
                await LoadRecentSessionsAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to retry execution";
                StatusMessage = "Retry failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Retry execution failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Retry failed";
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand]
    private async Task LoadRecommendationsAsync()
    {
        if (_currentChatSessionId == null || _currentChatSessionId == Guid.Empty)
        {
            return;
        }

        try
        {
            var sessionsResult = await _executionControlService.GetSessionsAsync(_currentChatSessionId.Value);
            if (sessionsResult.IsSuccess && sessionsResult.Value?.Count > 0)
            {
                var latestSession = sessionsResult.Value[0];
                var recommendationsResult = await _recommendationService.GetBySessionAsync(latestSession.Id);
                if (recommendationsResult.IsSuccess)
                {
                    Recommendations.Clear();
                    foreach (var rec in recommendationsResult.Value ?? Enumerable.Empty<AiRecommendation>())
                    {
                        Recommendations.Add(rec);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load recommendations");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task LoadRequestDraftsAsync()
    {
        if (_currentChatSessionId == null || _currentChatSessionId == Guid.Empty)
        {
            return;
        }

        try
        {
            var sessionsResult = await _executionControlService.GetSessionsAsync(_currentChatSessionId.Value);
            if (sessionsResult.IsSuccess && sessionsResult.Value?.Count > 0)
            {
                var latestSession = sessionsResult.Value[0];
                var draftsResult = await _requestDraftService.GetBySessionAsync(latestSession.Id);
                if (draftsResult.IsSuccess)
                {
                    RequestDrafts.Clear();
                    foreach (var draft in draftsResult.Value ?? Enumerable.Empty<AiRequestDraft>())
                    {
                        RequestDrafts.Add(draft);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load request drafts");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task LoadToolLogAsync()
    {
        if (_currentChatSessionId == null || _currentChatSessionId == Guid.Empty)
        {
            return;
        }

        try
        {
            var sessionsResult = await _executionControlService.GetSessionsAsync(_currentChatSessionId.Value);
            if (sessionsResult.IsSuccess && sessionsResult.Value?.Count > 0)
            {
                var latestSession = sessionsResult.Value[0];
                var toolLogResult = await _toolLogService.GetBySessionAsync(latestSession.Id);
                if (toolLogResult.IsSuccess)
                {
                    ToolLogEntries.Clear();
                    foreach (var entry in toolLogResult.Value ?? Enumerable.Empty<AiToolLogEntry>())
                    {
                        ToolLogEntries.Add(entry);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load tool log");
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ApproveDraftAsync()
    {
        if (SelectedDraft is null)
        {
            ErrorMessage = "No draft selected for approval.";
            return;
        }

        try
        {
            var result = await _approvalGuardService.ApproveDraftAsync(SelectedDraft.Id);
            if (result.IsSuccess)
            {
                StatusMessage = $"Draft approved: {SelectedDraft.Title}";
                await LoadRequestDraftsAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to approve draft";
                StatusMessage = "Approval failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Draft approval failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Approval failed";
        }
    }

    [RelayCommand]
    private async Task RejectDraftAsync()
    {
        if (SelectedDraft is null)
        {
            ErrorMessage = "No draft selected for rejection.";
            return;
        }

        try
        {
            var result = await _approvalGuardService.RejectDraftAsync(SelectedDraft.Id);
            if (result.IsSuccess)
            {
                StatusMessage = $"Draft rejected: {SelectedDraft.Title}";
                await LoadRequestDraftsAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to reject draft";
                StatusMessage = "Rejection failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Draft rejection failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Rejection failed";
        }
    }

    [RelayCommand]
    private async Task ConvertRecommendationToDraftAsync()
    {
        if (SelectedRecommendation is null)
        {
            ErrorMessage = "No recommendation selected.";
            return;
        }

        try
        {
            var result = await _recommendationService.ConvertToDraftAsync(SelectedRecommendation.Id);
            if (result.IsSuccess)
            {
                StatusMessage = $"Recommendation converted to draft: {SelectedRecommendation.Title}";
                await LoadRecommendationsAsync();
                await LoadRequestDraftsAsync();
            }
            else
            {
                ErrorMessage = result.Error ?? "Failed to convert recommendation to draft";
                StatusMessage = "Conversion failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Recommendation to draft conversion failed");
            ErrorMessage = ex.Message;
            StatusMessage = "Conversion failed";
        }
    }

    [RelayCommand]
    private async Task RefreshDiagnosticsAsync()
    {
        await LoadDiagnosticsAsync();
    }

    [RelayCommand]
    private async Task SelectExecutionSessionAsync(AiExecutionSession session)
    {
        SelectedExecutionSession = session;
        _currentExecutionSessionId = session.Id;

        // Update budget display
        StepsExecuted = session.StepsExecuted;
        ToolCallsExecuted = session.ToolCallsExecuted;
        TokensUsed = session.TokensUsed;
        MaxSteps = session.MaxSteps;
        MaxToolCalls = session.MaxToolCalls;
        MaxTokens = session.MaxTokens;
        BudgetSummary = session.GetBudgetSummary();
        ExecutionStatus = session.Status;
        ExecutionStatusDisplay = session.Status.ToString();

        // Calculate usage percent
        var maxTokens = session.MaxTokens > 0 ? session.MaxTokens : 1;
        BudgetUsagePercent = (double)session.TokensUsed / maxTokens * 100;

        // Load related data
        await LoadRecommendationsAsync();
        await LoadRequestDraftsAsync();
        await LoadToolLogAsync();
    }

    /// <summary>
    /// Sets the current chat session context for AI workspace operations.
    /// </summary>
    public void SetChatSessionContext(Guid chatSessionId)
    {
        _currentChatSessionId = chatSessionId;
        _logger.LogDebug("AI Workspace chat session context set. SessionId={SessionId}", chatSessionId);
    }

    private async Task LoadRecentSessionsAsync()
    {
        if (_currentChatSessionId == null || _currentChatSessionId == Guid.Empty)
        {
            return;
        }

        try
        {
            var sessionsResult = await _executionControlService.GetSessionsAsync(_currentChatSessionId.Value);
            if (sessionsResult.IsSuccess)
            {
                ExecutionSessions.Clear();
                foreach (var session in sessionsResult.Value ?? Enumerable.Empty<AiExecutionSession>())
                {
                    ExecutionSessions.Add(session);
                }

                // Update state from latest session
                if (sessionsResult.Value?.Count > 0)
                {
                    var latest = sessionsResult.Value[0];
                    ExecutionStatus = latest.Status;
                    ExecutionStatusDisplay = latest.Status.ToString();
                    StepsExecuted = latest.StepsExecuted;
                    ToolCallsExecuted = latest.ToolCallsExecuted;
                    TokensUsed = latest.TokensUsed;
                    MaxSteps = latest.MaxSteps;
                    MaxToolCalls = latest.MaxToolCalls;
                    MaxTokens = latest.MaxTokens;
                    BudgetSummary = latest.GetBudgetSummary();

                    var maxTokens = latest.MaxTokens > 0 ? latest.MaxTokens : 1;
                    BudgetUsagePercent = (double)latest.TokensUsed / maxTokens * 100;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load execution sessions");
            ErrorMessage = ex.Message;
        }
    }

    private async Task LoadDiagnosticsAsync()
    {
        try
        {
            var snapshotResult = await _diagnosticsService.BuildCurrentSnapshotAsync();
            if (snapshotResult.IsSuccess && snapshotResult.Value is not null)
            {
                CurrentDiagnostics = snapshotResult.Value;
                await _diagnosticsService.CaptureSnapshotAsync(snapshotResult.Value);
                IsDiagnosticsVisible = true;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load diagnostics");
            ErrorMessage = ex.Message;
        }
    }
}

/// <summary>
/// Budget preset for easy selection in UI.
/// </summary>
public sealed class AiBudgetPreset
{
    public string Name { get; set; } = string.Empty;
    public AiExecutionBudget Budget { get; set; } = new();
}
