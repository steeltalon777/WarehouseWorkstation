namespace WarehouseAIWorkstation.Application.Services;

public sealed class NavigationGuardService : INavigationGuardService
{
    public bool IsNavigationBlocked { get; private set; }

    public string BlockReason { get; private set; } = string.Empty;

    public void SetBlock(string reason)
    {
        IsNavigationBlocked = true;
        BlockReason = reason;
    }

    public void ClearBlock()
    {
        IsNavigationBlocked = false;
        BlockReason = string.Empty;
    }
}
