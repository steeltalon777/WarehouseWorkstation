using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI execution budget snapshots. Stage 6 — FR-12.
/// </summary>
public interface IAiExecutionBudgetSnapshotRepository
{
    /// <summary>
    /// Adds a new budget snapshot.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiExecutionBudgetSnapshot snapshot, CancellationToken ct = default);

    /// <summary>
    /// Gets all budget snapshots for a specific execution session.
    /// </summary>
    Task<Result<IReadOnlyList<AiExecutionBudgetSnapshot>>> GetByExecutionSessionIdAsync(Guid executionSessionId, CancellationToken ct = default);

    /// <summary>
    /// Gets the latest budget snapshot for a specific execution session.
    /// </summary>
    Task<Result<AiExecutionBudgetSnapshot?>> GetLatestAsync(Guid executionSessionId, CancellationToken ct = default);
}
