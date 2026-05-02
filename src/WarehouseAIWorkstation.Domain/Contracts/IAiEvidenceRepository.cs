using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI evidence records. Stage 6 — FR-4.
/// </summary>
public interface IAiEvidenceRepository
{
    /// <summary>
    /// Adds a new evidence record.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiEvidence evidence, CancellationToken ct = default);

    /// <summary>
    /// Gets a single evidence record by ID.
    /// </summary>
    Task<Result<AiEvidence?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all evidence for a specific AI session.
    /// </summary>
    Task<Result<IReadOnlyList<AiEvidence>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets all evidence linked to a specific recommendation.
    /// </summary>
    Task<Result<IReadOnlyList<AiEvidence>>> GetByRecommendationIdAsync(Guid recommendationId, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing evidence record.
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiEvidence evidence, CancellationToken ct = default);

    /// <summary>
    /// Deletes an evidence record.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
}
