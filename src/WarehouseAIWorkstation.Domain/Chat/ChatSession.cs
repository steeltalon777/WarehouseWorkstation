namespace WarehouseAIWorkstation.Domain.Chat;

public sealed class ChatSession
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime LastActivityAt { get; set; }

    public string? ModelProfileName { get; set; }

    public ChatMode Mode { get; set; }

    public ChatResponseStyle ResponseStyle { get; set; } = ChatResponseStyle.Standard;

    public int EstimatedTokens { get; set; }

    public int ContextWindowTokens { get; set; }

    public double ContextLoadPercent { get; set; }
}
