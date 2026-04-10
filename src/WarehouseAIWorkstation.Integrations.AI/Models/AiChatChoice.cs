namespace WarehouseAIWorkstation.Integrations.AI.Models;

public sealed class AiChatChoice
{
    public AiChatMessage Message { get; set; } = new();

    public string? FinishReason { get; set; }
}
