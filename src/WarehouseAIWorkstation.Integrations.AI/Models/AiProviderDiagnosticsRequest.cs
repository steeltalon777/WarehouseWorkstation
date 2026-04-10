namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiProviderDiagnosticsRequest
{
    public string ProviderType { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;
}
