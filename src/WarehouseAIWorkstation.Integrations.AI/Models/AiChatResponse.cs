namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiChatResponse
{
    public string? Id { get; set; }

    public IReadOnlyList<AiChatChoice> Choices { get; set; } = Array.Empty<AiChatChoice>();

    public int? PromptTokens { get; set; }

    public int? CompletionTokens { get; set; }
}
