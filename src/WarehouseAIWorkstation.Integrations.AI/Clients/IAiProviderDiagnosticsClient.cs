using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public interface IAiProviderDiagnosticsClient
{
    Task<Result<AiProviderCheckResult>> CheckConnectionAsync(AiProviderDiagnosticsRequest request, CancellationToken ct = default);

    Task<Result<IReadOnlyList<string>>> GetModelsAsync(AiProviderDiagnosticsRequest request, CancellationToken ct = default);
}
