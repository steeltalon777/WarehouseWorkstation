using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed class ChatMessageViewModel : ViewModelBase
{
    public ChatMessageViewModel(ChatMessage message)
    {
        Message = message;
    }

    public ChatMessage Message { get; }

    public string RoleDisplay => Message.Role switch
    {
        ChatMessageRole.System => "Система",
        ChatMessageRole.User => "Пользователь",
        ChatMessageRole.Assistant => "Ассистент",
        ChatMessageRole.Tool => "Tool",
        ChatMessageRole.Status => "Статус",
        _ => Message.Role.ToString()
    };

    public string Text => Message.Text;

    public string CreatedAtDisplay => Message.CreatedAt.ToString("dd.MM.yyyy HH:mm");

    public string TokensDisplay => $"~{Message.EstimatedTokens:N0}".Replace(",", " ");

    public bool HasAttachments => Message.HasAttachments;
}
