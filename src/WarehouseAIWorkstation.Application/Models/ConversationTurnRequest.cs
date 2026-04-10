using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;

namespace WarehouseAIWorkstation.Application.Models;

public sealed class ConversationTurnRequest
{
    public Guid SessionId { get; set; }

    public string UserText { get; set; } = string.Empty;

    public ChatMode Mode { get; set; }

    public ChatResponseStyle ResponseStyle { get; set; } = ChatResponseStyle.Standard;

    public ModelProfile ModelProfile { get; set; } = new();

    public TimeContext TimeContext { get; set; } = new();

    public TokenEstimate TokenEstimate { get; set; } = new();

    public string SystemContext { get; set; } = string.Empty;

    public string RuntimeContext { get; set; } = string.Empty;

    public string AttachmentContextBlock { get; set; } = string.Empty;

    public IReadOnlyList<ChatMessage> History { get; set; } = Array.Empty<ChatMessage>();
}
