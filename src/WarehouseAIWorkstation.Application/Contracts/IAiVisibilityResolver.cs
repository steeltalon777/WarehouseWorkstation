using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Determines whether AI features should be visible in the current session.
/// </summary>
public interface IAiVisibilityResolver
{
    bool CanSeeAiFeatures();

    void Refresh(AppSettings settings);
}

public sealed class AiVisibilityResolver : IAiVisibilityResolver
{
    private readonly ICurrentSessionService _currentSessionService;
    private bool _aiGloballyEnabled = true;

    public AiVisibilityResolver(ICurrentSessionService currentSessionService)
    {
        _currentSessionService = currentSessionService;
    }

    public bool CanSeeAiFeatures()
    {
        if (!_aiGloballyEnabled)
        {
            return false;
        }

        var session = _currentSessionService.CurrentSession;
        if (session is null)
        {
            return false;
        }

        // For now, all authenticated users can see AI features if globally enabled.
        // Future: role-based AI restrictions could go here.
        return true;
    }

    public void Refresh(AppSettings settings)
    {
        // AI is globally enabled if provider type and base URL are configured.
        _aiGloballyEnabled = !string.IsNullOrWhiteSpace(settings.AiProviderType)
            && !string.IsNullOrWhiteSpace(settings.AiBaseUrl);
    }
}
