namespace WarehouseAIWorkstation.Application.Services;

public sealed class StartupNavigationRequest : IStartupNavigationRequest
{
    private bool _openSettingsRequested;

    public void RequestOpenSettings()
    {
        _openSettingsRequested = true;
    }

    public bool ConsumeOpenSettingsRequest()
    {
        if (!_openSettingsRequested)
        {
            return false;
        }

        _openSettingsRequested = false;
        return true;
    }
}
