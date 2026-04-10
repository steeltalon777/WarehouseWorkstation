using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Secrets;

public interface ISecretStore
{
    Task<Result<string?>> GetAsync(string key, CancellationToken ct = default);

    Task<Result> SetAsync(string key, string value, CancellationToken ct = default);

    Task<Result> RemoveAsync(string key, CancellationToken ct = default);
}
