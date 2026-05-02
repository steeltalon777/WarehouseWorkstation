using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI request drafts. Stage 6 — FR-10.
/// </summary>
public interface IAiRequestDraftRepository
{
    /// <summary>
    /// Adds a new request draft.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiRequestDraft draft, CancellationToken ct = default);

    /// <summary>
    /// Gets a single request draft by ID.
    /// </summary>
    Task<Result<AiRequestDraft?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all drafts for a specific AI session.
    /// </summary>
    Task<Result<IReadOnlyList<AiRequestDraft>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets drafts filtered by status.
    /// </summary>
    Task<Result<IReadOnlyList<AiRequestDraft>>> GetByStatusAsync(AiRequestDraftStatus status, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing request draft.
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiRequestDraft draft, CancellationToken ct = default);

    /// <summary>
    /// Deletes a request draft.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
}
