using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Determines whether AI features should be visible in the current session.
/// Stage 6 — FR-15: AI hidden when globally disabled.
/// </summary>
public interface IAiVisibilityResolver
{
    /// <summary>
    /// Returns true if AI features should be visible in the UI.
    /// </summary>
    bool CanSeeAiFeatures();

    /// <summary>
    /// Returns true if the AI Workspace (Stage 6) should be visible.
    /// This is a stricter check than CanSeeAiFeatures — requires execution capabilities.
    /// </summary>
    bool CanSeeAiWorkspace();

    /// <summary>
    /// Returns true if Full Run mode is available for the current user/session.
    /// </summary>
    bool CanUseFullRun();

    /// <summary>
    /// Returns the reason why AI is disabled (for diagnostics).
    /// </summary>
    string GetDisabledReason();

    /// <summary>
    /// Refreshes the resolver state from current settings.
    /// </summary>
    void Refresh(AppSettings settings);
}

public sealed class AiVisibilityResolver : IAiVisibilityResolver
{
    private readonly ICurrentSessionService _currentSessionService;
    private bool _aiGloballyEnabled = true;
    private string _disabledReason = string.Empty;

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

    public bool CanSeeAiWorkspace()
    {
        // AI Workspace requires the same conditions as AI features for now.
        // Future: could have separate permission for workspace vs basic chat.
        return CanSeeAiFeatures();
    }

    public bool CanUseFullRun()
    {
        // Full Run requires AI workspace to be visible.
        // Future: could restrict to specific roles (e.g., storekeeper+).
        return CanSeeAiWorkspace();
    }

    public string GetDisabledReason()
    {
        if (_aiGloballyEnabled)
        {
            return string.Empty;
        }

        return string.IsNullOrWhiteSpace(_disabledReason)
            ? "AI globally disabled in settings"
            : _disabledReason;
    }

    public void Refresh(AppSettings settings)
    {
        // AI is globally enabled if provider type and base URL are configured.
        var wasEnabled = _aiGloballyEnabled;
        _aiGloballyEnabled = !string.IsNullOrWhiteSpace(settings.AiProviderType)
            && !string.IsNullOrWhiteSpace(settings.AiBaseUrl);

        if (!string.IsNullOrWhiteSpace(settings.AiProviderType) && string.IsNullOrWhiteSpace(settings.AiBaseUrl))
        {
            _disabledReason = "AI provider selected but base URL not configured";
        }
        else if (string.IsNullOrWhiteSpace(settings.AiProviderType))
        {
            _disabledReason = "AI provider not selected";
        }
        else
        {
            _disabledReason = string.Empty;
        }

        if (wasEnabled != _aiGloballyEnabled)
        {
            // Could raise an event here for UI to update visibility
        }
    }
}
