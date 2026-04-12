using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Service for persisting and retrieving bootstrap sync snapshots.
/// </summary>
public interface IBootstrapSnapshotService
{
    Task<BootstrapSyncSnapshot?> GetSnapshotAsync(CancellationToken ct = default);
    Task SaveSnapshotAsync(BootstrapSyncSnapshot snapshot, CancellationToken ct = default);
}
