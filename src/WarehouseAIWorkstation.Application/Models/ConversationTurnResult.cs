namespace WarehouseAIWorkstation.Application.Models;

public sealed class ConversationTurnResult
{
    public bool IsSuccess { get; set; }

    public string? AssistantText { get; set; }

    public string? ErrorMessage { get; set; }

    public int PromptEstimatedTokens { get; set; }

    public int CompletionEstimatedTokens { get; set; }

    public string? FinishReason { get; set; }

    public string? ProviderMessageId { get; set; }

    public long LatencyMs { get; set; }
}
