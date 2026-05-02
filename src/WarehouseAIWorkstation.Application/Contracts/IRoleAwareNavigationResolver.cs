using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Enums;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Resolves which navigation items are visible for the current session.
/// </summary>
public interface IRoleAwareNavigationResolver
{
    bool IsPageVisible(AppPageKey pageKey);

    IReadOnlyList<AppPageKey> GetVisiblePages();
}

public sealed class RoleAwareNavigationResolver : IRoleAwareNavigationResolver
{
    private readonly ICurrentSessionService _currentSessionService;
    private readonly IAiVisibilityResolver _aiVisibilityResolver;

    public RoleAwareNavigationResolver(
        ICurrentSessionService currentSessionService,
        IAiVisibilityResolver aiVisibilityResolver)
    {
        _currentSessionService = currentSessionService;
        _aiVisibilityResolver = aiVisibilityResolver;
    }

    public bool IsPageVisible(AppPageKey pageKey)
    {
        var session = _currentSessionService.CurrentSession;
        if (session is null)
        {
            // No session — only login/dashboard might be visible
            return false;
        }

        // Root sees everything
        if (session.IsRoot)
        {
            return true;
        }

        // Role-based visibility
        var role = session.Role?.ToLowerInvariant() ?? string.Empty;

        return pageKey switch
        {
            AppPageKey.Dashboard => true,
            AppPageKey.Chat => _aiVisibilityResolver.CanSeeAiFeatures(),
            AppPageKey.DirectoryWorkspace => true, // All roles can read directories
            AppPageKey.Attachments => _aiVisibilityResolver.CanSeeAiFeatures(),
            AppPageKey.Evidence => _aiVisibilityResolver.CanSeeAiFeatures(),
            AppPageKey.Recommendations => _aiVisibilityResolver.CanSeeAiFeatures(),
            AppPageKey.ToolLog => _aiVisibilityResolver.CanSeeAiFeatures(),
            AppPageKey.Diagnostics => role is "chief_storekeeper" or "storekeeper",
            AppPageKey.Settings => true,

            // Stage 4: Root-only administration pages
            AppPageKey.RootSync => true, // Already gated by session.IsRoot above
            AppPageKey.RootAi => true,
            AppPageKey.RootLocalUsers => true,
            AppPageKey.RootLogsDiagnostics => true,

            // Stage 7: Workspace modules
            AppPageKey.Balances => role is "chief_storekeeper" or "storekeeper" or "warehouseman",
            AppPageKey.Operations => role is "chief_storekeeper" or "storekeeper",
            AppPageKey.DocumentsPrint => role is "chief_storekeeper" or "storekeeper" or "accountant",

            _ => false
        };
    }

    public IReadOnlyList<AppPageKey> GetVisiblePages()
    {
        return Enum.GetValues<AppPageKey>()
            .Where(IsPageVisible)
            .ToList()
            .AsReadOnly();
    }
}
