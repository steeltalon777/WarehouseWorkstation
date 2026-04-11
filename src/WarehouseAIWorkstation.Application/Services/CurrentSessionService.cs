using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class CurrentSessionService : ICurrentSessionService
{
    private LocalSession? _currentSession;

    public LocalSession? CurrentSession => _currentSession;

    public event Action? SessionChanged;

    public void SetSession(LocalSession session)
    {
        _currentSession = session;
        SessionChanged?.Invoke();
    }

    public void ClearSession()
    {
        _currentSession = null;
        SessionChanged?.Invoke();
    }

    public void UpdateSessionFromAuthContext(
        string role,
        bool isRoot,
        string? defaultSite,
        IReadOnlyList<string>? availableSites,
        TokenStatus tokenStatus)
    {
        if (_currentSession is null)
        {
            return;
        }

        _currentSession.Role = role;
        _currentSession.IsRoot = isRoot;
        _currentSession.SiteContextSummary = defaultSite ?? string.Empty;
        if (availableSites is not null && availableSites.Count > 0)
        {
            _currentSession.SiteContextSummary += $" (+{availableSites.Count})";
        }
        _currentSession.TokenStatus = tokenStatus;
        _currentSession.AuthContextRefreshedAt = DateTimeOffset.UtcNow;

        SessionChanged?.Invoke();
    }
}
