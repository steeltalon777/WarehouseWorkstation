namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiChatRequest
{
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public double Temperature { get; set; } = 0.2;

    public int MaxTokens { get; set; }

    public bool Stream { get; set; }

    public IReadOnlyList<AiChatMessage> Messages { get; set; } = Array.Empty<AiChatMessage>();
}
