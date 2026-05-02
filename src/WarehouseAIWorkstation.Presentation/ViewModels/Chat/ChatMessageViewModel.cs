using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed class ChatMessageViewModel : ViewModelBase
{
    private bool _isStreaming;
    private string _text;
    private int _estimatedTokens;

    public ChatMessageViewModel(ChatMessage message)
    {
        Message = message;
        _text = message.Text;
        _estimatedTokens = message.EstimatedTokens;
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

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public int EstimatedTokens
    {
        get => _estimatedTokens;
        set => SetProperty(ref _estimatedTokens, value);
    }

    public string CreatedAtDisplay => Message.CreatedAt.ToString("dd.MM.yyyy HH:mm");

    public string TokensDisplay => $"~{EstimatedTokens:N0}".Replace(",", " ");

    public bool HasAttachments => Message.HasAttachments;

    public bool IsStreaming
    {
        get => _isStreaming;
        set => SetProperty(ref _isStreaming, value);
    }
}
