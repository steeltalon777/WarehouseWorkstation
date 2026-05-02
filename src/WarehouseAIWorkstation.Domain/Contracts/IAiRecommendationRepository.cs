using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI recommendations. Stage 6 — FR-5.
/// </summary>
public interface IAiRecommendationRepository
{
    /// <summary>
    /// Adds a new recommendation.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiRecommendation recommendation, CancellationToken ct = default);

    /// <summary>
    /// Gets a single recommendation by ID.
    /// </summary>
    Task<Result<AiRecommendation?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all recommendations for a specific AI session.
    /// </summary>
    Task<Result<IReadOnlyList<AiRecommendation>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets recommendations filtered by status.
    /// </summary>
    Task<Result<IReadOnlyList<AiRecommendation>>> GetByStatusAsync(AiRecommendationStatus status, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing recommendation.
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiRecommendation recommendation, CancellationToken ct = default);

    /// <summary>
    /// Deletes a recommendation.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
}
