using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Manages local user lifecycle including password and sync token binding.
/// </summary>
public interface ILocalUserService
{
    Task<Result<IReadOnlyList<LocalUser>>> GetAllUsersAsync(CancellationToken ct = default);
    Task<Result<LocalUser>> CreateUserAsync(string username, string displayName, CancellationToken ct = default);
    Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default);
    Task<Result> ToggleUserActiveAsync(Guid userId, CancellationToken ct = default);
    Task<Result> SetSyncTokenAsync(Guid userId, string encryptedToken, CancellationToken ct = default);
    Task<Result> SetLocalPasswordAsync(Guid userId, string password, CancellationToken ct = default);
}
