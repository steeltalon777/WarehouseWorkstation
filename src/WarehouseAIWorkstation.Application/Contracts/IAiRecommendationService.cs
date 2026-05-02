using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI recommendation management — creation, update,
/// linking evidence, and conversion to request draft. Stage 6 — FR-5.
/// </summary>
public interface IAiRecommendationService
{
    /// <summary>
    /// Creates a new AI recommendation.
    /// </summary>
    Task<Result<Guid>> CreateAsync(AiRecommendation recommendation, CancellationToken ct = default);

    /// <summary>
    /// Gets a recommendation by ID.
    /// </summary>
    Task<Result<AiRecommendation?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all recommendations for a session.
    /// </summary>
    Task<Result<IReadOnlyList<AiRecommendation>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets recommendations filtered by status.
    /// </summary>
    Task<Result<IReadOnlyList<AiRecommendation>>> GetByStatusAsync(AiRecommendationStatus status, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing recommendation.
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiRecommendation recommendation, CancellationToken ct = default);

    /// <summary>
    /// Updates the status of a recommendation.
    /// </summary>
    Task<Result<bool>> UpdateStatusAsync(Guid id, AiRecommendationStatus status, CancellationToken ct = default);

    /// <summary>
    /// Links evidence to a recommendation.
    /// </summary>
    Task<Result<bool>> LinkEvidenceAsync(Guid recommendationId, Guid evidenceId, CancellationToken ct = default);

    /// <summary>
    /// Gets all evidence linked to a recommendation.
    /// </summary>
    Task<Result<IReadOnlyList<AiEvidence>>> GetEvidenceAsync(Guid recommendationId, CancellationToken ct = default);

    /// <summary>
    /// Converts a recommendation into a request draft.
    /// The recommendation status is updated to 'Drafted'.
    /// </summary>
    Task<Result<Guid>> ConvertToDraftAsync(Guid recommendationId, CancellationToken ct = default);

    /// <summary>
    /// Deletes a recommendation.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
}
