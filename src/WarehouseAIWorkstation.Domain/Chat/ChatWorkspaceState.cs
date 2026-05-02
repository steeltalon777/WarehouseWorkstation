namespace WarehouseAIWorkstation.Domain.Chat;

public enum ChatWorkspaceState
{
    Idle = 0,
    PreparingContext = 1,
    Sending = 2,
    WaitingForResponse = 3,
    ResponseReady = 4,
    Error = 5,
    Streaming = 6
}
