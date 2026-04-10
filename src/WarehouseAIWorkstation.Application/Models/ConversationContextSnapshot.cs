namespace WarehouseAIWorkstation.Application.Models;

public sealed class ConversationContextSnapshot
{
    public string SystemContext { get; set; } = string.Empty;

    public string RuntimeContext { get; set; } = string.Empty;

    public string AttachmentContextBlock { get; set; } = string.Empty;

    public string UserInput { get; set; } = string.Empty;

    public int EstimatedTokens { get; set; }
}
