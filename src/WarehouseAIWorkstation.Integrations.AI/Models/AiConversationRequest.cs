namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiConversationRequest
{
    public string ProviderType { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public double Temperature { get; set; } = 0.2d;

    public int MaxTokens { get; set; } = 4096;

    public IReadOnlyList<AiConversationMessage> Messages { get; set; } = Array.Empty<AiConversationMessage>();
}
