using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public interface IBootstrapSyncClient
{
    Task<Result<BootstrapSyncResult>> RunInitialSetupAsync(
        string baseUrl,
        string rootUserToken,
        string deviceToken,
        CancellationToken ct = default);
}
