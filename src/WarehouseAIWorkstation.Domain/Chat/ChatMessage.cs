namespace WarehouseAIWorkstation.Domain.Chat;

public sealed class ChatMessage
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public ChatMessageRole Role { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public int EstimatedTokens { get; set; }

    public bool HasAttachments { get; set; }
}
