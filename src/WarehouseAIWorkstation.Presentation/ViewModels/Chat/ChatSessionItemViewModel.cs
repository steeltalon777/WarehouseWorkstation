using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Presentation.ViewModels.Chat;

public sealed class ChatSessionItemViewModel : ViewModelBase
{
    public ChatSessionItemViewModel(ChatSession session)
    {
        Session = session;
        Refresh();
    }

    public ChatSession Session { get; }

    public string Title { get; private set; } = string.Empty;

    public string LastActivityDisplay { get; private set; } = string.Empty;

    public string ModeDisplay { get; private set; } = string.Empty;

    public string ContextDisplay { get; private set; } = string.Empty;

    public void Refresh()
    {
        Title = Session.Title;
        LastActivityDisplay = Session.LastActivityAt.ToString("dd.MM HH:mm");
        ModeDisplay = ChatWorkspaceViewModel.ToModeDisplay(Session.Mode);
        ContextDisplay = $"~{Session.EstimatedTokens:N0} / {Session.ContextWindowTokens:N0}".Replace(",", " ");
        OnPropertyChanged(string.Empty);
    }
}
