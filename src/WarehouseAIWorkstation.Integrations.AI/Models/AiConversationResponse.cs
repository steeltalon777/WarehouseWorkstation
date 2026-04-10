namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiConversationResponse
{
    public string AssistantText { get; set; } = string.Empty;

    public int? PromptTokens { get; set; }

    public int? CompletionTokens { get; set; }

    public string? FinishReason { get; set; }

    public string? ProviderMessageId { get; set; }

    public long LatencyMs { get; set; }

    public string? RawBody { get; set; }
}
