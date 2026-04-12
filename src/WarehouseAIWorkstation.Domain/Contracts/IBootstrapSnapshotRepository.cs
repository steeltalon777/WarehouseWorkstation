using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for bootstrap sync snapshot.
/// </summary>
public interface IBootstrapSnapshotRepository
{
    Task<BootstrapSyncSnapshot?> GetSnapshotAsync(CancellationToken ct = default);
    Task SaveSnapshotAsync(BootstrapSyncSnapshot snapshot, CancellationToken ct = default);
}
