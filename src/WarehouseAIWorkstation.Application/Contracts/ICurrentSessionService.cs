using WarehouseAIWorkstation.Domain.Users;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Manages the current user session lifecycle.
/// </summary>
public interface ICurrentSessionService
{
    LocalSession? CurrentSession { get; }

    event Action? SessionChanged;

    void SetSession(LocalSession session);

    void ClearSession();

    void UpdateSessionFromAuthContext(
        string role,
        bool isRoot,
        string? defaultSite,
        IReadOnlyList<string>? availableSites,
        Domain.Users.TokenStatus tokenStatus);
}
