using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public interface IAuthContextClient
{
    Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default);
}
