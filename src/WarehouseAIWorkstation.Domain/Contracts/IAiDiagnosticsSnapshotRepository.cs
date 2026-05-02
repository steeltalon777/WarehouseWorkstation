using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persistent AI diagnostics snapshots. Stage 6 — FR-7.
/// </summary>
public interface IAiDiagnosticsSnapshotRepository
{
    /// <summary>
    /// Adds a new diagnostics snapshot.
    /// </summary>
    Task<Result<Guid>> AddAsync(AiDiagnosticsSnapshot snapshot, CancellationToken ct = default);

    /// <summary>
    /// Gets the most recent diagnostics snapshot.
    /// </summary>
    Task<Result<AiDiagnosticsSnapshot?>> GetLatestAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets recent diagnostics snapshots (limited by count).
    /// </summary>
    Task<Result<IReadOnlyList<AiDiagnosticsSnapshot>>> GetRecentAsync(int limit, CancellationToken ct = default);
}
