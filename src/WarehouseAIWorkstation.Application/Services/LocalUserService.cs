using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class LocalUserService : ILocalUserService
{
    private readonly ILocalUserStore _localUserStore;
    private readonly ISecretStore _secretStore;
    private readonly IPasswordHashService _passwordHashService;
    private readonly ILogger<LocalUserService> _logger;

    private const string PasswordHashKeyPrefix = "local_user_password_hash_";

    public LocalUserService(
        ILocalUserStore localUserStore,
        ISecretStore secretStore,
        IPasswordHashService passwordHashService,
        ILogger<LocalUserService> logger)
    {
        _localUserStore = localUserStore;
        _secretStore = secretStore;
        _passwordHashService = passwordHashService;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<LocalUser>>> GetAllUsersAsync(CancellationToken ct = default)
    {
        return await _localUserStore.GetAllAsync(ct);
    }

    public async Task<Result<LocalUser>> CreateUserAsync(string username, string displayName, CancellationToken ct = default)
    {
        var user = new LocalUser
        {
            Username = username,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? username : displayName
        };

        var saveResult = await _localUserStore.SaveAsync(user, ct);
        if (!saveResult.IsSuccess)
        {
            return Result<LocalUser>.Failure(saveResult.Error ?? "Failed to save user.", saveResult.ErrorCode);
        }

        _logger.LogInformation("Local user created: {UserId} ({Username})", user.LocalUserId, user.Username);
        return Result<LocalUser>.Success(user);
    }

    public async Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        return await _localUserStore.DeleteAsync(userId, ct);
    }

    public async Task<Result> ToggleUserActiveAsync(Guid userId, CancellationToken ct = default)
    {
        var userResult = await _localUserStore.GetByIdAsync(userId, ct);
        if (!userResult.IsSuccess || userResult.Value is null)
        {
            return Result.Failure("User not found.", "user_not_found");
        }

        userResult.Value.IsActive = !userResult.Value.IsActive;
        userResult.Value.UpdatedAt = DateTimeOffset.UtcNow;
        return await _localUserStore.SaveAsync(userResult.Value, ct);
    }

    public async Task<Result> SetSyncTokenAsync(Guid userId, string encryptedToken, CancellationToken ct = default)
    {
        var bindingResult = await _localUserStore.GetBindingAsync(userId, ct);
        LocalUserBinding binding;

        if (bindingResult.IsSuccess && bindingResult.Value is not null)
        {
            binding = bindingResult.Value;
        }
        else
        {
            binding = new LocalUserBinding { LocalUserId = userId };
        }

        binding.EncryptedSyncToken = encryptedToken;
        binding.TokenStatus = TokenStatus.Unknown;
        return await _localUserStore.SaveBindingAsync(binding, ct);
    }

    public async Task<Result> SetLocalPasswordAsync(Guid userId, string password, CancellationToken ct = default)
    {
        var hashResult = _passwordHashService.Hash(password);
        if (!hashResult.IsSuccess)
        {
            return Result.Failure(hashResult.Error ?? "Failed to hash password.", hashResult.ErrorCode);
        }

        var hashKey = $"{PasswordHashKeyPrefix}{userId:N}";
        var setResult = await _secretStore.SetAsync(hashKey, hashResult.Value!, ct);
        if (!setResult.IsSuccess)
        {
            return setResult;
        }

        // Update user flag
        var userResult = await _localUserStore.GetByIdAsync(userId, ct);
        if (userResult.IsSuccess && userResult.Value is not null)
        {
            userResult.Value.HasLocalPassword = true;
            userResult.Value.UpdatedAt = DateTimeOffset.UtcNow;
            await _localUserStore.SaveAsync(userResult.Value, ct);
        }

        return Result.Success();
    }
}
