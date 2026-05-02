using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI request draft management — creation, editing, statuses,
/// and apply flow with approval guard. Stage 6 — FR-10.
/// </summary>
public interface IAiRequestDraftService
{
    /// <summary>
    /// Creates a new request draft.
    /// </summary>
    Task<Result<Guid>> CreateAsync(AiRequestDraft draft, CancellationToken ct = default);

    /// <summary>
    /// Gets a draft by ID.
    /// </summary>
    Task<Result<AiRequestDraft?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all drafts for a session.
    /// </summary>
    Task<Result<IReadOnlyList<AiRequestDraft>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets drafts filtered by status.
    /// </summary>
    Task<Result<IReadOnlyList<AiRequestDraft>>> GetByStatusAsync(AiRequestDraftStatus status, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing draft (user edits it).
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiRequestDraft draft, CancellationToken ct = default);

    /// <summary>
    /// Marks a draft as ready for review.
    /// </summary>
    Task<Result<bool>> MarkReadyForReviewAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Marks a draft as applied (mutate executed successfully).
    /// This should only be called after approval guard passes.
    /// </summary>
    Task<Result<bool>> MarkAppliedAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Cancels a draft.
    /// </summary>
    Task<Result<bool>> CancelAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Deletes a draft.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all evidence linked to a draft (direct + via recommendations).
    /// </summary>
    Task<Result<IReadOnlyList<AiEvidence>>> GetEvidenceAsync(Guid draftId, CancellationToken ct = default);
}
