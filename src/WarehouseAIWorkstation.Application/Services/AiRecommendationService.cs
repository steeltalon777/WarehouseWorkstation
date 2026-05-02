using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiRecommendationService.
/// Manages AI recommendations: creation, update, evidence linking, and conversion to request drafts.
/// Stage 6 — FR-5.
/// </summary>
public sealed class AiRecommendationService : IAiRecommendationService
{
    private readonly IAiRecommendationRepository _recommendationRepository;
    private readonly IAiEvidenceRepository _evidenceRepository;
    private readonly IAiRequestDraftRepository _draftRepository;
    private readonly ILogger<AiRecommendationService> _logger;

    public AiRecommendationService(
        IAiRecommendationRepository recommendationRepository,
        IAiEvidenceRepository evidenceRepository,
        IAiRequestDraftRepository draftRepository,
        ILogger<AiRecommendationService> logger)
    {
        _recommendationRepository = recommendationRepository;
        _evidenceRepository = evidenceRepository;
        _draftRepository = draftRepository;
        _logger = logger;
    }

    public async Task<Result<Guid>> CreateAsync(AiRecommendation recommendation, CancellationToken ct = default)
    {
        var result = await _recommendationRepository.AddAsync(recommendation, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to create recommendation. SessionId={SessionId}", recommendation.SessionId);
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation(
            "Recommendation created. Id={Id}, SessionId={SessionId}, Mode={Mode}, ProblemType={ProblemType}",
            recommendation.Id, recommendation.SessionId, recommendation.Mode, recommendation.ProblemType);

        return result;
    }

    public async Task<Result<AiRecommendation?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _recommendationRepository.GetByIdAsync(id, ct);
    }

    public async Task<Result<IReadOnlyList<AiRecommendation>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        return await _recommendationRepository.GetBySessionIdAsync(sessionId, ct);
    }

    public async Task<Result<IReadOnlyList<AiRecommendation>>> GetByStatusAsync(AiRecommendationStatus status, CancellationToken ct = default)
    {
        return await _recommendationRepository.GetByStatusAsync(status, ct);
    }

    public async Task<Result<bool>> UpdateAsync(AiRecommendation recommendation, CancellationToken ct = default)
    {
        recommendation.UpdatedAt = DateTime.UtcNow;
        var result = await _recommendationRepository.UpdateAsync(recommendation, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to update recommendation. Id={Id}", recommendation.Id);
            return Result<bool>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation("Recommendation updated. Id={Id}", recommendation.Id);
        return result;
    }

    public async Task<Result<bool>> UpdateStatusAsync(Guid id, AiRecommendationStatus status, CancellationToken ct = default)
    {
        var recResult = await _recommendationRepository.GetByIdAsync(id, ct);
        if (!recResult.IsSuccess || recResult.Value is null)
        {
            return Result<bool>.Failure("Recommendation not found.", "recommendation_not_found");
        }

        var recommendation = recResult.Value;
        recommendation.Status = status;
        recommendation.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _recommendationRepository.UpdateAsync(recommendation, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to update recommendation status. Id={Id}, Status={Status}", id, status);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Recommendation status updated. Id={Id}, Status={Status}", id, status);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> LinkEvidenceAsync(Guid recommendationId, Guid evidenceId, CancellationToken ct = default)
    {
        var recResult = await _recommendationRepository.GetByIdAsync(recommendationId, ct);
        if (!recResult.IsSuccess || recResult.Value is null)
        {
            return Result<bool>.Failure("Recommendation not found.", "recommendation_not_found");
        }

        var evidenceResult = await _evidenceRepository.GetByIdAsync(evidenceId, ct);
        if (!evidenceResult.IsSuccess || evidenceResult.Value is null)
        {
            return Result<bool>.Failure("Evidence not found.", "evidence_not_found");
        }

        var recommendation = recResult.Value;
        var evidence = evidenceResult.Value;

        // Link evidence to recommendation
        var existingIds = recommendation.EvidenceIds.ToList();
        if (!existingIds.Contains(evidenceId))
        {
            existingIds.Add(evidenceId);
            recommendation.EvidenceIds = existingIds;
        }

        // Also update the evidence record with the recommendation link
        evidence.RecommendationId = recommendationId;
        await _evidenceRepository.UpdateAsync(evidence, ct);

        recommendation.UpdatedAt = DateTime.UtcNow;
        var updateResult = await _recommendationRepository.UpdateAsync(recommendation, ct);
        if (!updateResult.IsSuccess)
        {
            _logger.LogError(updateResult.Error, "Failed to link evidence to recommendation. RecId={RecId}, EvidenceId={EvidenceId}", recommendationId, evidenceId);
            return Result<bool>.Failure(updateResult.Error!, updateResult.ErrorCode);
        }

        _logger.LogInformation("Evidence linked to recommendation. RecId={RecId}, EvidenceId={EvidenceId}", recommendationId, evidenceId);
        return Result<bool>.Success(true);
    }

    public async Task<Result<IReadOnlyList<AiEvidence>>> GetEvidenceAsync(Guid recommendationId, CancellationToken ct = default)
    {
        return await _evidenceRepository.GetByRecommendationIdAsync(recommendationId, ct);
    }

    public async Task<Result<Guid>> ConvertToDraftAsync(Guid recommendationId, CancellationToken ct = default)
    {
        var recResult = await _recommendationRepository.GetByIdAsync(recommendationId, ct);
        if (!recResult.IsSuccess || recResult.Value is null)
        {
            return Result<Guid>.Failure("Recommendation not found.", "recommendation_not_found");
        }

        var recommendation = recResult.Value;

        // Check that recommendation can be converted
        if (recommendation.Status is AiRecommendationStatus.Rejected or AiRecommendationStatus.Expired)
        {
            return Result<Guid>.Failure(
                $"Cannot convert recommendation in '{recommendation.Status}' state to draft.",
                "recommendation_invalid_state");
        }

        // Gather evidence
        var evidenceResult = await _evidenceRepository.GetByRecommendationIdAsync(recommendationId, ct);
        var evidenceIds = evidenceResult.IsSuccess && evidenceResult.Value != null
            ? evidenceResult.Value.Select(e => e.Id).ToList()
            : new List<Guid>();

        // Create request draft from recommendation
        var draft = new AiRequestDraft
        {
            SessionId = recommendation.SessionId,
            Mode = recommendation.Mode,
            Title = recommendation.Title,
            Summary = recommendation.Summary,
            TargetDomain = recommendation.ProblemType,
            ProposedPayload = recommendation.SuggestedNextStep,
            Assumptions = recommendation.Reason,
            Risks = recommendation.Confidence == "low" ? "Low confidence recommendation — verify carefully." : string.Empty,
            EvidenceIds = evidenceIds,
            RecommendationIds = new[] { recommendationId },
            Status = AiRequestDraftStatus.New,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var draftResult = await _draftRepository.AddAsync(draft, ct);
        if (!draftResult.IsSuccess)
        {
            _logger.LogError(draftResult.Error, "Failed to create draft from recommendation. RecId={RecId}", recommendationId);
            return Result<Guid>.Failure(draftResult.Error!, draftResult.ErrorCode);
        }

        // Update recommendation status to Drafted
        recommendation.Status = AiRecommendationStatus.Drafted;
        recommendation.UpdatedAt = DateTime.UtcNow;
        await _recommendationRepository.UpdateAsync(recommendation, ct);

        _logger.LogInformation(
            "Recommendation converted to draft. RecId={RecId}, DraftId={DraftId}",
            recommendationId, draft.Id);

        return Result<Guid>.Success(draft.Id);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var result = await _recommendationRepository.DeleteAsync(id, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to delete recommendation. Id={Id}", id);
            return Result<bool>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogInformation("Recommendation deleted. Id={Id}", id);
        return result;
    }
}
