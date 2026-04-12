using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Persistent storage for local user profiles and bindings.
/// </summary>
public interface ILocalUserStore
{
    Task<Result<IReadOnlyList<LocalUser>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<LocalUser?>> GetByIdAsync(Guid userId, CancellationToken ct = default);
    Task<Result<LocalUser?>> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<Result> SaveAsync(LocalUser user, CancellationToken ct = default);
    Task<Result> DeleteAsync(Guid userId, CancellationToken ct = default);
    Task<Result<LocalUserBinding?>> GetBindingAsync(Guid userId, CancellationToken ct = default);
    Task<Result> SaveBindingAsync(LocalUserBinding binding, CancellationToken ct = default);
    Task<Result> DeleteBindingAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Migrates local users from JSON settings to SQLite storage.
    /// Returns the number of users migrated.
    /// </summary>
    Task<Result<int>> MigrateFromJsonAsync(
        IReadOnlyList<LocalUser> jsonUsers,
        IReadOnlyList<LocalUserBinding> jsonBindings,
        CancellationToken ct = default);
}
