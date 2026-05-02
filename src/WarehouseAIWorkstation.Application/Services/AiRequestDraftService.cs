using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiRequestDraftService.
/// Manages AI request drafts: creation, editing, statuses, and apply flow with approval guard.
/// Stage 6 — FR-10.
/// </summary>
public sealed class AiRequestDraftService : IAiRequestDraftService
{
    private readonly IAiRequestDraftRepository _draftRepository;
    private readonly IAiEvidenceRepository _evidenceRepository;
    private readonly IAiRecommendationRepository _recommendationRepository;
    private readonly IAiApprovalGuardService _approvalGuard;
    private readonly ILogger<AiRequestDraftService> _logger;

    public AiRequestDraftService(
        IAiRequestDraftRepository draftRepository,
        IAiEvidenceRepository evidenceRepository,
        IAiRecommendationRepository recommendationRepository,
        IAiApprovalGuardService approvalGuard,
        ILogger<AiRequestDraftService> logger)
    {
        _draftRepository = draftRepository;
        _evidenceRepository = evidenceRepository;
        _recommendationRepository = recommendationRepository;
        _approvalGuard = approvalGuard;
        _logger = logger;
    }

    public async Task<Result<Guid>> CreateAsync(AiRequestDraft draft, CancellationToken ct = default)
    {
        var result = await _draftRepository.AddAsync(draft, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to create request draft. SessionId={SessionId}", draft.SessionId);
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation(
            "Request draft created. Id={Id}, SessionId={SessionId}, Mode={Mode}, Title={Title}",
            draft.Id, draft.SessionId, draft.Mode, draft.Title);

        return result;
    }

    public async Task<Result<AiRequestDraft?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _draftRepository.GetByIdAsync(id, ct);
    }

    public async Task<Result<IReadOnlyList<AiRequestDraft>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        return await _draftRepository.GetBySessionIdAsync(sessionId, ct);
    }

    public async Task<Result<IReadOnlyList<AiRequestDraft>>> GetByStatusAsync(AiRequestDraftStatus status, CancellationToken ct = default)
    {
        return await _draftRepository.GetByStatusAsync(status, ct);
    }

    public async Task<Result<bool>> UpdateAsync(AiRequestDraft draft, CancellationToken ct = default)
    {
        // Cannot edit drafts that are already applied, rejected, or cancelled
        if (draft.Status is AiRequestDraftStatus.Applied or AiRequestDraftStatus.Rejected or AiRequestDraftStatus.Cancelled)
        {
            return Result<bool>.Failure(
                $"Cannot update draft in '{draft.Status}' state.",
                "draft_invalid_state");
        }

        draft.UpdatedAt = DateTime.UtcNow;
        var result = await _draftRepository.UpdateAsync(draft, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to update request draft. Id={Id}", draft.Id);
            return Result<bool>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation("Request draft updated. Id={Id}", draft.Id);
        return result;
    }

    public async Task<Result<bool>> MarkReadyForReviewAsync(Guid id, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(id, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<bool>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;
        draft.Status = AiRequestDraftStatus.ReadyForReview;
        draft.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _draftRepository.UpdateAsync(draft, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to mark draft ready for review. Id={Id}", id);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Draft marked ready for review. Id={Id}", id);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> MarkAppliedAsync(Guid id, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(id, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<bool>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;

        // Approval guard: draft must be approved before apply
        var guardResult = await _approvalGuard.CheckDraftApplyAsync(id, ct);
        if (!guardResult.IsSuccess || guardResult.Value is null || !guardResult.Value.IsAllowed)
        {
            await _approvalGuard.RecordBlockedAttemptAsync(
                $"Draft {id} apply blocked: {guardResult.Value?.ErrorMessage ?? "Not allowed"}", ct);

            return Result<bool>.Failure(
                $"Apply blocked by approval guard: {guardResult.Value?.ErrorMessage ?? "Draft not approved"}",
                "approval_guard_blocked");
        }

        draft.Status = AiRequestDraftStatus.Applied;
        draft.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _draftRepository.UpdateAsync(draft, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to mark draft as applied. Id={Id}", id);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Draft marked as applied. Id={Id}", id);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> CancelAsync(Guid id, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(id, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<bool>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;

        if (draft.Status == AiRequestDraftStatus.Applied)
        {
            return Result<bool>.Failure("Cannot cancel an already applied draft.", "draft_already_applied");
        }

        draft.Status = AiRequestDraftStatus.Cancelled;
        draft.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _draftRepository.UpdateAsync(draft, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to cancel draft. Id={Id}", id);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Draft cancelled. Id={Id}", id);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var result = await _draftRepository.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to delete request draft. Id={Id}", id);
            return Result<bool>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation("Request draft deleted. Id={Id}", id);
        return result;
    }

    public async Task<Result<IReadOnlyList<AiEvidence>>> GetEvidenceAsync(Guid draftId, CancellationToken ct = default)
    {
        var draftResult = await _draftRepository.GetByIdAsync(draftId, ct);
        if (!draftResult.IsSuccess || draftResult.Value is null)
        {
            return Result<IReadOnlyList<AiEvidence>>.Failure("Request draft not found.", "draft_not_found");
        }

        var draft = draftResult.Value;
        var allEvidence = new List<AiEvidence>();

        // Get direct evidence
        foreach (var evidenceId in draft.EvidenceIds)
        {
            var evidenceResult = await _evidenceRepository.GetByIdAsync(evidenceId, ct);
            if (evidenceResult.IsSuccess && evidenceResult.Value is not null)
            {
                allEvidence.Add(evidenceResult.Value);
            }
        }

        // Get evidence via recommendations
        foreach (var recId in draft.RecommendationIds)
        {
            var recEvidenceResult = await _evidenceRepository.GetByRecommendationIdAsync(recId, ct);
            if (recEvidenceResult.IsSuccess && recEvidenceResult.Value != null)
            {
                allEvidence.AddRange(recEvidenceResult.Value);
            }
        }

        return Result<IReadOnlyList<AiEvidence>>.Success(allEvidence.DistinctBy(e => e.Id).ToList());
    }
}
