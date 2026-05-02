using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiApprovalGuardService.
/// Blocks any mutate-like transition without explicit user confirmation.
/// Stage 6 — FR-11.
/// </summary>
public sealed class AiApprovalGuardService : IAiApprovalGuardService
{
    private readonly IAiRequestDraftRepository _draftRepository;
    private readonly IAiEvidenceRepository _evidenceRepository;
    private readonly IAiRecommendationRepository _recommendationRepository;
    private readonly IAiDiagnosticsSnapshotRepository _diagnosticsRepository;
    private readonly ILogger<AiApprovalGuardService> _logger;

    // In-memory counter for blocked attempts (persisted via diagnostics snapshots)
    private int _blockedAttemptsCount;

    public AiApprovalGuardService(
        IAiRequestDraftRepository draftRepository,
        IAiEvidenceRepository evidenceRepository,
        IAiRecommendationRepository recommendationRepository,
        IAiDiagnosticsSnapshotRepository diagnosticsRepository,
        ILogger<AiApprovalGuardService> logger)
    {
        _draftRepository = draftRepository;
        _evidenceRepository = evidenceRepository;
        _recommendationRepository = recommendationRepository;
        _diagnosticsRepository = diagnosticsRepository;
        _logger = logger;
    }

    public async Task<Result<AiGuardResult>> CheckDraftApplyAsync(Guid draftId, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(draftId, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<AiGuardResult>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;

        // Draft must be in Approved status to proceed
        if (draft.Status != AiRequestDraftStatus.Approved)
        {
            return Result<AiGuardResult>.Success(new AiGuardResult
            {
                IsAllowed = false,
                ActionDescription = draft.Title,
                Reason = $"Draft is in '{draft.Status}' state. Must be 'Approved' before apply.",
                EvidenceIds = draft.EvidenceIds,
                RiskAssessment = draft.Risks,
                HasRequiredRole = true,
                ErrorMessage = null
            });
        }

        // Gather all evidence for this draft
        var evidenceIds = draft.EvidenceIds.ToList();
        if (draft.RecommendationIds.Count > 0)
        {
            foreach (var recId in draft.RecommendationIds)
            {
                var recResult = await _recommendationRepository.GetByIdAsync(recId, ct);
                if (recResult.IsSuccess && recResult.Value is not null)
                {
                    evidenceIds.AddRange(recResult.Value.EvidenceIds);
                }
            }
        }

        // Build guard result with full context
        return Result<AiGuardResult>.Success(new AiGuardResult
        {
            IsAllowed = true,
            ActionDescription = draft.Title,
            Reason = draft.Summary,
            EvidenceIds = evidenceIds.Distinct().ToList(),
            RiskAssessment = string.IsNullOrWhiteSpace(draft.Risks)
                ? "No specific risks identified."
                : draft.Risks,
            HasRequiredRole = true, // TODO: integrate with role-aware authorization
            ErrorMessage = null
        });
    }

    public async Task<Result<bool>> ApproveDraftAsync(Guid draftId, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(draftId, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<bool>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;

        // Guard check: draft must be ready for review
        if (draft.Status is AiRequestDraftStatus.Applied or AiRequestDraftStatus.Rejected or AiRequestDraftStatus.Cancelled)
        {
            return Result<bool>.Failure(
                $"Cannot approve draft in '{draft.Status}' state.",
                "draft_invalid_state");
        }

        draft.Status = AiRequestDraftStatus.Approved;
        draft.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _draftRepository.UpdateAsync(draft, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to approve draft. Id={Id}", draftId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Draft approved. Id={Id}, Title={Title}", draftId, draft.Title);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> RejectDraftAsync(Guid draftId, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(draftId, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<bool>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;

        if (draft.Status is AiRequestDraftStatus.Applied or AiRequestDraftStatus.Rejected or AiRequestDraftStatus.Cancelled)
        {
            return Result<bool>.Failure(
                $"Cannot reject draft in '{draft.Status}' state.",
                "draft_invalid_state");
        }

        draft.Status = AiRequestDraftStatus.Rejected;
        draft.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _draftRepository.UpdateAsync(draft, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to reject draft. Id={Id}", draftId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Draft rejected. Id={Id}, Title={Title}", draftId, draft.Title);
        return Result<bool>.Success(true);
    }

    public Task<Result<bool>> RecordBlockedAttemptAsync(string reason, CancellationToken ct = default)
    {
        _blockedAttemptsCount++;
        _logger.LogWarning("Approval guard blocked an attempt. Reason={Reason}, TotalBlocked={Count}", reason, _blockedAttemptsCount);
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<Result<int>> GetBlockedAttemptsCountAsync(CancellationToken ct = default)
    {
        return Task.FromResult(Result<int>.Success(_blockedAttemptsCount));
    }
}
