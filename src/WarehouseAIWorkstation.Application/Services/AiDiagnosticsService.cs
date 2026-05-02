using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiDiagnosticsService.
/// Collects and displays the state of the AI subsystem.
/// Stage 6 — FR-7.
/// </summary>
public sealed class AiDiagnosticsService : IAiDiagnosticsService
{
    private readonly IAiDiagnosticsSnapshotRepository _diagnosticsRepository;
    private readonly IAiExecutionSessionRepository _executionSessionRepository;
    private readonly IAiToolLogRepository _toolLogRepository;
    private readonly IAiApprovalGuardService _approvalGuard;
    private readonly ISettingsService _settingsService;
    private readonly IModelProfileService _modelProfileService;
    private readonly ILogger<AiDiagnosticsService> _logger;

    public AiDiagnosticsService(
        IAiDiagnosticsSnapshotRepository diagnosticsRepository,
        IAiExecutionSessionRepository executionSessionRepository,
        IAiToolLogRepository toolLogRepository,
        IAiApprovalGuardService approvalGuard,
        ISettingsService settingsService,
        IModelProfileService modelProfileService,
        ILogger<AiDiagnosticsService> logger)
    {
        _diagnosticsRepository = diagnosticsRepository;
        _executionSessionRepository = executionSessionRepository;
        _toolLogRepository = toolLogRepository;
        _approvalGuard = approvalGuard;
        _settingsService = settingsService;
        _modelProfileService = modelProfileService;
        _logger = logger;
    }

    public async Task<Result<Guid>> CaptureSnapshotAsync(AiDiagnosticsSnapshot snapshot, CancellationToken ct = default)
    {
        var result = await _diagnosticsRepository.AddAsync(snapshot, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to capture AI diagnostics snapshot");
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogDebug("AI diagnostics snapshot captured. Id={Id}", snapshot.Id);
        return result;
    }

    public async Task<Result<AiDiagnosticsSnapshot?>> GetLatestSnapshotAsync(CancellationToken ct = default)
    {
        return await _diagnosticsRepository.GetLatestAsync(ct);
    }

    public async Task<Result<IReadOnlyList<AiDiagnosticsSnapshot>>> GetRecentSnapshotsAsync(int limit, CancellationToken ct = default)
    {
        return await _diagnosticsRepository.GetRecentAsync(limit, ct);
    }

    public async Task<Result<AiDiagnosticsSnapshot>> BuildCurrentSnapshotAsync(CancellationToken ct = default)
    {
        var snapshot = new AiDiagnosticsSnapshot
        {
            CapturedAt = DateTime.UtcNow
        };

        // Load settings to determine if AI is enabled
        var settingsResult = await _settingsService.LoadAsync(ct);
        if (settingsResult.IsSuccess && settingsResult.Value is not null)
        {
            var settings = settingsResult.Value;
            snapshot.IsGloballyEnabled = !string.IsNullOrWhiteSpace(settings.AiBaseUrl);
            snapshot.ProviderName = string.IsNullOrWhiteSpace(settings.AiBaseUrl) ? "Not configured" : settings.AiBaseUrl;
            snapshot.ModelName = settings.AiModel ?? "Not selected";
            snapshot.BudgetConfig = $"Steps: {settings.AiMaxSteps}, ToolCalls: {settings.AiMaxToolCalls}, Tokens: {settings.AiMaxTokens}";
        }
        else
        {
            snapshot.IsGloballyEnabled = false;
            snapshot.ProviderName = "Settings unavailable";
            snapshot.ModelName = "N/A";
            snapshot.BudgetConfig = "N/A";
        }

        // Get model profile info
        try
        {
            var profiles = _modelProfileService.GetBuiltInProfiles();
            var currentProfile = profiles.FirstOrDefault(p => p.ModelName == snapshot.ModelName);
            if (currentProfile is not null)
            {
                snapshot.ProviderName = $"Built-in: {currentProfile.ProfileName}";
            }
        }
        catch
        {
            // Non-critical, continue with default values
        }

        // Count execution stats
        var sessionsResult = await _executionSessionRepository.GetRecentAsync(1000, ct);
        if (sessionsResult.IsSuccess && sessionsResult.Value != null)
        {
            var sessions = sessionsResult.Value;
            snapshot.CancelledRunsCount = sessions.Count(s => s.Status is AiExecutionStatus.Cancelled or AiExecutionStatus.StoppedByUser);

            var lastSuccess = sessions.Where(s => s.Status == AiExecutionStatus.Completed).MaxBy(s => s.CompletedAt)?.CompletedAt;
            snapshot.LastSuccessfulRunAt = lastSuccess;

            var lastFailed = sessions.Where(s => s.Status == AiExecutionStatus.Failed).MaxBy(s => s.CompletedAt)?.CompletedAt;
            snapshot.LastErrorAt = lastFailed;

            var lastFailedSession = sessions.Where(s => s.Status == AiExecutionStatus.Failed).OrderByDescending(s => s.CompletedAt).FirstOrDefault();
            snapshot.LastErrorMessage = lastFailedSession?.ErrorMessage;
        }

        // Get guard blocked count
        var guardBlockedResult = await _approvalGuard.GetBlockedAttemptsCountAsync(ct);
        if (guardBlockedResult.IsSuccess)
        {
            snapshot.GuardBlockedCount = guardBlockedResult.Value;
        }

        // Count tool execution errors
        var toolLogResult = await _toolLogRepository.GetTotalCountAsync(ct);
        if (toolLogResult.IsSuccess)
        {
            // Count entries with error status
            var recentToolLogs = await _toolLogRepository.GetRecentEntriesAsync(1000, ct);
            if (recentToolLogs.IsSuccess && recentToolLogs.Value != null)
            {
                snapshot.ToolExecutionErrorsCount = recentToolLogs.Value.Count(e => e.Status == "failed");
            }
        }

        // Determine health state
        snapshot.HealthState = DetermineHealthState(snapshot);

        return Result<AiDiagnosticsSnapshot>.Success(snapshot);
    }

    private static string DetermineHealthState(AiDiagnosticsSnapshot snapshot)
    {
        if (!snapshot.IsGloballyEnabled)
        {
            return "disabled";
        }

        if (snapshot.LastErrorAt.HasValue &&
            snapshot.LastSuccessfulRunAt.HasValue &&
            snapshot.LastErrorAt.Value > snapshot.LastSuccessfulRunAt.Value)
        {
            return "degraded";
        }

        if (snapshot.ToolExecutionErrorsCount > 10 || snapshot.GuardBlockedCount > 5)
        {
            return "degraded";
        }

        if (snapshot.LastErrorAt is null && snapshot.LastSuccessfulRunAt.HasValue)
        {
            return "healthy";
        }

        if (!snapshot.LastSuccessfulRunAt.HasValue && !snapshot.LastErrorAt.HasValue)
        {
            return "unknown";
        }

        return "degraded";
    }
}
