using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IBootstrapSnapshotService.
/// </summary>
public sealed class BootstrapSnapshotService : IBootstrapSnapshotService
{
    private readonly IBootstrapSnapshotRepository _repository;

    public BootstrapSnapshotService(IBootstrapSnapshotRepository repository)
    {
        _repository = repository;
    }

    public async Task<BootstrapSyncSnapshot?> GetSnapshotAsync(CancellationToken ct = default)
    {
        return await _repository.GetSnapshotAsync(ct);
    }

    public async Task SaveSnapshotAsync(BootstrapSyncSnapshot snapshot, CancellationToken ct = default)
    {
        await _repository.SaveSnapshotAsync(snapshot, ct);
    }
}
