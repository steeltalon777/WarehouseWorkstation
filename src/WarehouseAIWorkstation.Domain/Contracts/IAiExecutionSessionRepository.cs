using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI execution sessions. Stage 6 — FR-8.
/// </summary>
public interface IAiExecutionSessionRepository
{
    /// <summary>
    /// Adds a new execution session.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiExecutionSession session, CancellationToken ct = default);

    /// <summary>
    /// Gets a single execution session by ID.
    /// </summary>
    Task<Result<AiExecutionSession?>> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets all execution sessions for a specific chat session.
    /// </summary>
    Task<Result<IReadOnlyList<AiExecutionSession>>> GetByChatSessionIdAsync(Guid chatSessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets execution sessions filtered by status.
    /// </summary>
    Task<Result<IReadOnlyList<AiExecutionSession>>> GetByStatusAsync(AiExecutionStatus status, CancellationToken ct = default);

    /// <summary>
    /// Gets the most recent execution sessions.
    /// </summary>
    Task<Result<IReadOnlyList<AiExecutionSession>>> GetRecentAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing execution session.
    /// </summary>
    Task<Result<bool>> UpdateAsync(AiExecutionSession session, CancellationToken ct = default);

    /// <summary>
    /// Deletes an execution session.
    /// </summary>
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
}
