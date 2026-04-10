using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AiModelCatalogService : IAiModelCatalogService
{
    private readonly IAiProviderDiagnosticsClient _aiProviderDiagnosticsClient;

    public AiModelCatalogService(IAiProviderDiagnosticsClient aiProviderDiagnosticsClient)
    {
        _aiProviderDiagnosticsClient = aiProviderDiagnosticsClient;
    }

    public Task<Result<IReadOnlyList<string>>> GetAvailableModelsAsync(
        string providerType,
        string baseUrl,
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        return _aiProviderDiagnosticsClient.GetModelsAsync(
            new AiProviderDiagnosticsRequest
            {
                ProviderType = providerType,
                BaseUrl = baseUrl,
                ApiKey = apiKey
            },
            cancellationToken);
    }
}
