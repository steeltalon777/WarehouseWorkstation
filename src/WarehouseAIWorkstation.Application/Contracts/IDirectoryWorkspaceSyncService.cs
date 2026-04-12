using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IDirectoryWorkspaceSyncService
{
    Task<Result> EnsureCacheReadyAsync(CancellationToken ct = default);

    Task<Result> RefreshAsync(CancellationToken ct = default);
}
