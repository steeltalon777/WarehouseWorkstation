using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public interface ISyncDiagnosticsClient
{
    Task<Result<SyncCheckResult>> CheckHealthAsync(string baseUrl, CancellationToken ct = default);

    Task<Result<SyncCheckResult>> CheckReadyAsync(string baseUrl, CancellationToken ct = default);

    Task<Result<SyncAuthIdentityResult>> CheckAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default);
}
