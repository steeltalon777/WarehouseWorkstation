using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Contract for AI diagnostics — collecting and displaying the state of the AI subsystem.
/// Stage 6 — FR-7.
/// </summary>
public interface IAiDiagnosticsService
{
    /// <summary>
    /// Captures a current diagnostics snapshot of the AI subsystem.
    /// </summary>
    Task<Result<Guid>> CaptureSnapshotAsync(AiDiagnosticsSnapshot snapshot, CancellationToken ct = default);

    /// <summary>
    /// Gets the latest diagnostics snapshot.
    /// </summary>
    Task<Result<AiDiagnosticsSnapshot?>> GetLatestSnapshotAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets recent diagnostics snapshots.
    /// </summary>
    Task<Result<IReadOnlyList<AiDiagnosticsSnapshot>>> GetRecentSnapshotsAsync(int limit, CancellationToken ct = default);

    /// <summary>
    /// Builds a current diagnostics snapshot from live data.
    /// </summary>
    Task<Result<AiDiagnosticsSnapshot>> BuildCurrentSnapshotAsync(CancellationToken ct = default);
}
