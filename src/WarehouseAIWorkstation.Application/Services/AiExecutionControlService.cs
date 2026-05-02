using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiExecutionControlService.
/// Manages the full lifecycle of AI execution sessions: Run, Stop, Cancel, Retry, budget tracking.
/// Stage 6 — FR-8, FR-12, FR-13.
/// </summary>
public sealed class AiExecutionControlService : IAiExecutionControlService
{
    private readonly IAiExecutionSessionRepository _executionSessionRepository;
    private readonly IAiExecutionBudgetSnapshotRepository _budgetSnapshotRepository;
    private readonly INavigationGuardService _navigationGuard;
    private readonly ICurrentSessionService _currentSession;
    private readonly ILogger<AiExecutionControlService> _logger;

    public AiExecutionControlService(
        IAiExecutionSessionRepository executionSessionRepository,
        IAiExecutionBudgetSnapshotRepository budgetSnapshotRepository,
        INavigationGuardService navigationGuard,
        ICurrentSessionService currentSession,
        ILogger<AiExecutionControlService> logger)
    {
        _executionSessionRepository = executionSessionRepository;
        _budgetSnapshotRepository = budgetSnapshotRepository;
        _navigationGuard = navigationGuard;
        _currentSession = currentSession;
        _logger = logger;
    }

    public async Task<Result<Guid>> StartAsync(Guid chatSessionId, ChatMode mode, AiExecutionBudget budget, CancellationToken ct = default)
    {
        var user = _currentSession.CurrentSession;
        var session = new AiExecutionSession
        {
            ChatSessionId = chatSessionId,
            Mode = mode,
            Status = AiExecutionStatus.Running,
            MaxSteps = budget.MaxSteps,
            MaxToolCalls = budget.MaxToolCalls,
            MaxDurationSeconds = budget.MaxDurationSeconds,
            MaxTokens = budget.MaxTokens,
            ExecutedBy = user?.Username ?? "system",
            StartedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await _executionSessionRepository.AddAsync(session, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to create execution session. ChatSessionId={ChatSessionId}, Mode={Mode}", chatSessionId, mode);
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _navigationGuard.SetBlock("Выполняется AI-анализ. Дождитесь завершения.");

        _logger.LogInformation(
            "Execution session started. Id={Id}, ChatSessionId={ChatSessionId}, Mode={Mode}, ExecutedBy={ExecutedBy}, Budget={Budget}",
            session.Id, chatSessionId, mode, session.ExecutedBy, session.GetBudgetSummary());

        // Capture initial budget snapshot
        await CaptureBudgetSnapshotAsync(session.Id, ct);

        return Result<Guid>.Success(session.Id);
    }

    public async Task<Result<bool>> StopAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        if (session.Status is not (AiExecutionStatus.Running or AiExecutionStatus.Queued))
        {
            return Result<bool>.Failure(
                $"Cannot stop session in '{session.Status}' state. Only Running or Queued sessions can be stopped.",
                "execution_session_invalid_state");
        }

        session.Status = AiExecutionStatus.StoppedByUser;
        session.CompletedAt = DateTime.UtcNow;
        session.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to stop execution session. Id={Id}", executionSessionId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        _navigationGuard.ClearBlock();

        _logger.LogInformation("Execution session stopped by user. Id={Id}", executionSessionId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> CancelAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        if (session.Status is not (AiExecutionStatus.Running or AiExecutionStatus.Queued))
        {
            return Result<bool>.Failure(
                $"Cannot cancel session in '{session.Status}' state.",
                "execution_session_invalid_state");
        }

        session.Status = AiExecutionStatus.Cancelled;
        session.CompletedAt = DateTime.UtcNow;
        session.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to cancel execution session. Id={Id}", executionSessionId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        _navigationGuard.ClearBlock();

        _logger.LogInformation("Execution session cancelled. Id={Id}", executionSessionId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<Guid>> RetryAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<Guid>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var oldSession = sessionResult.Value;
        if (oldSession.Status is not (AiExecutionStatus.Failed or AiExecutionStatus.Cancelled or AiExecutionStatus.StoppedByUser or AiExecutionStatus.BudgetExhausted))
        {
            return Result<Guid>.Failure(
                $"Cannot retry session in '{oldSession.Status}' state. Only Failed, Cancelled, StoppedByUser, or BudgetExhausted sessions can be retried.",
                "execution_session_invalid_state");
        }

        // Create a new execution session with the same configuration
        var newSession = new AiExecutionSession
        {
            ChatSessionId = oldSession.ChatSessionId,
            Mode = oldSession.Mode,
            Status = AiExecutionStatus.Running,
            MaxSteps = oldSession.MaxSteps,
            MaxToolCalls = oldSession.MaxToolCalls,
            MaxDurationSeconds = oldSession.MaxDurationSeconds,
            MaxTokens = oldSession.MaxTokens,
            StartedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var result = await _executionSessionRepository.AddAsync(newSession, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to create retry execution session. OriginalId={Id}", executionSessionId);
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation(
            "Execution session retried. OriginalId={OriginalId}, NewId={NewId}",
            executionSessionId, newSession.Id);

        await CaptureBudgetSnapshotAsync(newSession.Id, ct);

        return Result<Guid>.Success(newSession.Id);
    }

    public async Task<Result<bool>> CompleteAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        session.Status = AiExecutionStatus.Completed;
        session.CompletedAt = DateTime.UtcNow;
        session.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to complete execution session. Id={Id}", executionSessionId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        _navigationGuard.ClearBlock();

        _logger.LogInformation("Execution session completed. Id={Id}", executionSessionId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> FailAsync(Guid executionSessionId, string errorMessage, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        session.Status = AiExecutionStatus.Failed;
        session.ErrorMessage = errorMessage;
        session.CompletedAt = DateTime.UtcNow;
        session.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to mark execution session as failed. Id={Id}", executionSessionId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        _navigationGuard.ClearBlock();

        _logger.LogWarning("Execution session failed. Id={Id}, Error={Error}", executionSessionId, errorMessage);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> RecordStepAsync(Guid executionSessionId, int tokensUsed, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        if (session.Status != AiExecutionStatus.Running)
        {
            return Result<bool>.Failure("Session is not running.", "execution_session_not_running");
        }

        session.StepsExecuted++;
        session.TokensUsed += tokensUsed;
        session.UpdatedAt = DateTime.UtcNow;

        // Check budget exhaustion
        if (session.IsBudgetExhausted())
        {
            session.Status = AiExecutionStatus.BudgetExhausted;
            session.CompletedAt = DateTime.UtcNow;
            _navigationGuard.ClearBlock();
            _logger.LogWarning(
                "Execution session budget exhausted. Id={Id}, Budget={Budget}",
                executionSessionId, session.GetBudgetSummary());
        }

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> RecordToolCallAsync(Guid executionSessionId, int tokensUsed, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        if (session.Status != AiExecutionStatus.Running)
        {
            return Result<bool>.Failure("Session is not running.", "execution_session_not_running");
        }

        session.ToolCallsExecuted++;
        session.TokensUsed += tokensUsed;
        session.UpdatedAt = DateTime.UtcNow;

        // Check budget exhaustion
        if (session.IsBudgetExhausted())
        {
            session.Status = AiExecutionStatus.BudgetExhausted;
            session.CompletedAt = DateTime.UtcNow;
            _navigationGuard.ClearBlock();
            _logger.LogWarning(
                "Execution session budget exhausted (tool call). Id={Id}, Budget={Budget}",
                executionSessionId, session.GetBudgetSummary());
        }

        var updateResult = await _executionSessionRepository.UpdateAsync(session, ct);
        if (!updateResult.IsSuccess)
        {
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        await CaptureBudgetSnapshotAsync(executionSessionId, ct);

        return Result<bool>.Success(true);
    }

    public async Task<Result<AiExecutionSession?>> GetSessionAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        return await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
    }

    public async Task<Result<IReadOnlyList<AiExecutionSession>>> GetSessionsAsync(Guid chatSessionId, CancellationToken ct = default)
    {
        return await _executionSessionRepository.GetByChatSessionIdAsync(chatSessionId, ct);
    }

    public async Task<Result<AiExecutionSession?>> GetActiveSessionAsync(Guid chatSessionId, CancellationToken ct = default)
    {
        var sessionsResult = await _executionSessionRepository.GetByChatSessionIdAsync(chatSessionId, ct);
        if (!sessionsResult.IsSuccess)
        {
            return Result<AiExecutionSession?>.Failure(sessionsResult.Error!, sessionsResult.ErrorCode);
        }

        var activeSession = (sessionsResult.Value ?? Enumerable.Empty<AiExecutionSession>()).FirstOrDefault(s =>
            s.Status is AiExecutionStatus.Running or AiExecutionStatus.Queued);

        return Result<AiExecutionSession?>.Success(activeSession);
    }

    public async Task<Result<bool>> IsBudgetExhaustedAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<bool>.Failure("Execution session not found.", "execution_session_not_found");
        }

        return Result<bool>.Success(sessionResult.Value.IsBudgetExhausted());
    }

    public async Task<Result<Guid>> CaptureBudgetSnapshotAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var sessionResult = await _executionSessionRepository.GetByIdAsync(executionSessionId, ct);
        if (!sessionResult.IsSuccess || sessionResult.Value is null)
        {
            return Result<Guid>.Failure("Execution session not found.", "execution_session_not_found");
        }

        var session = sessionResult.Value;
        var elapsedSeconds = session.StartedAt.HasValue
            ? (DateTime.UtcNow - session.StartedAt.Value).TotalSeconds
            : 0;

        var snapshot = new AiExecutionBudgetSnapshot
        {
            ExecutionSessionId = executionSessionId,
            StepsExecuted = session.StepsExecuted,
            ToolCallsExecuted = session.ToolCallsExecuted,
            TokensUsed = session.TokensUsed,
            ElapsedSeconds = elapsedSeconds,
            CapturedAt = DateTime.UtcNow
        };

        var result = await _budgetSnapshotRepository.AddAsync(snapshot, ct);
        return result;
    }

    public async Task<Result<AiExecutionBudgetSnapshot?>> GetLatestBudgetSnapshotAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        return await _budgetSnapshotRepository.GetLatestAsync(executionSessionId, ct);
    }
}
