using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Serialization;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Users;

/// <summary>
/// JSON-based persistent store for local users and their bindings.
/// Stores non-secret metadata in settings.json and delegates secret storage to ISecretStore.
/// </summary>
public sealed class JsonLocalUserStore : ILocalUserStore
{
    private const string SecretKeyPrefix = "local_user_sync_token_";
    private const string PasswordHashKeyPrefix = "local_user_password_hash_";

    private readonly ISecretStore _secretStore;
    private readonly ISettingsStore _settingsStore;
    private readonly ILogger<JsonLocalUserStore> _logger;

    public JsonLocalUserStore(
        ISecretStore secretStore,
        ISettingsStore settingsStore,
        ILogger<JsonLocalUserStore> logger)
    {
        _secretStore = secretStore;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<LocalUser>>> GetAllAsync(CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result<IReadOnlyList<LocalUser>>.Failure(
                settings.Error ?? "Failed to load settings for local users.",
                settings.ErrorCode);
        }

        var users = settings.Value.LocalUsers ?? new List<LocalUser>();
        return Result<IReadOnlyList<LocalUser>>.Success(users.ToList().AsReadOnly());
    }

    public async Task<Result<LocalUser?>> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var allResult = await GetAllAsync(ct);
        if (!allResult.IsSuccess)
        {
            return Result<LocalUser?>.Failure(allResult.Error ?? "Failed to load local users.", allResult.ErrorCode);
        }

        var user = allResult.Value?.FirstOrDefault(u => u.LocalUserId == userId);
        return Result<LocalUser?>.Success(user);
    }

    public async Task<Result<LocalUser?>> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var allResult = await GetAllAsync(ct);
        if (!allResult.IsSuccess)
        {
            return Result<LocalUser?>.Failure(allResult.Error ?? "Failed to load local users.", allResult.ErrorCode);
        }

        var user = allResult.Value?.FirstOrDefault(
            u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
        return Result<LocalUser?>.Success(user);
    }

    public async Task<Result> SaveAsync(LocalUser user, CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result.Failure(settings.Error ?? "Failed to load settings.", settings.ErrorCode);
        }

        var users = settings.Value.LocalUsers ?? new List<LocalUser>();
        var existingIndex = users.FindIndex(u => u.LocalUserId == user.LocalUserId);

        user.UpdatedAt = DateTimeOffset.UtcNow;

        if (existingIndex >= 0)
        {
            users[existingIndex] = user;
        }
        else
        {
            users.Add(user);
        }

        settings.Value.LocalUsers = users;
        return await _settingsStore.SaveAsync(settings.Value, ct);
    }

    public async Task<Result> DeleteAsync(Guid userId, CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result.Failure(settings.Error ?? "Failed to load settings.", settings.ErrorCode);
        }

        var users = settings.Value.LocalUsers ?? new List<LocalUser>();
        var user = users.FirstOrDefault(u => u.LocalUserId == userId);
        if (user is null)
        {
            return Result.Success(); // Already deleted
        }

        users.Remove(user);
        settings.Value.LocalUsers = users;

        var saveResult = await _settingsStore.SaveAsync(settings.Value, ct);
        if (!saveResult.IsSuccess)
        {
            return saveResult;
        }

        // Also remove binding secrets
        await RemoveUserSecretsAsync(userId, ct);
        return Result.Success();
    }

    public async Task<Result<LocalUserBinding?>> GetBindingAsync(Guid userId, CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result<LocalUserBinding?>.Failure(
                settings.Error ?? "Failed to load settings.", settings.ErrorCode);
        }

        var binding = settings.Value.LocalUserBindings?.FirstOrDefault(b => b.LocalUserId == userId);
        if (binding is null)
        {
            return Result<LocalUserBinding?>.Success(null);
        }

        // Load encrypted token from secret store
        var tokenKey = $"{SecretKeyPrefix}{userId:N}";
        var tokenResult = await _secretStore.GetAsync(tokenKey, ct);
        if (tokenResult.IsSuccess && !string.IsNullOrWhiteSpace(tokenResult.Value))
        {
            binding.EncryptedSyncToken = tokenResult.Value!;
        }

        return Result<LocalUserBinding?>.Success(binding);
    }

    public async Task<Result> SaveBindingAsync(LocalUserBinding binding, CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result.Failure(settings.Error ?? "Failed to load settings.", settings.ErrorCode);
        }

        var bindings = settings.Value.LocalUserBindings ?? new List<LocalUserBinding>();
        var existingIndex = bindings.FindIndex(b => b.LocalUserId == binding.LocalUserId);

        // Don't store the encrypted token in settings — only in secret store
        var tokenToStore = binding.EncryptedSyncToken;
        binding.EncryptedSyncToken = string.Empty; // Clear before saving to settings

        if (existingIndex >= 0)
        {
            // Preserve the existing binding's token if not provided
            if (string.IsNullOrWhiteSpace(tokenToStore))
            {
                tokenToStore = bindings[existingIndex].EncryptedSyncToken;
            }
            bindings[existingIndex] = binding;
        }
        else
        {
            bindings.Add(binding);
        }

        settings.Value.LocalUserBindings = bindings;
        var saveResult = await _settingsStore.SaveAsync(settings.Value, ct);
        if (!saveResult.IsSuccess)
        {
            return saveResult;
        }

        // Store encrypted token in secret store
        if (!string.IsNullOrWhiteSpace(tokenToStore))
        {
            var tokenKey = $"{SecretKeyPrefix}{binding.LocalUserId:N}";
            return await _secretStore.SetAsync(tokenKey, tokenToStore, ct);
        }

        return Result.Success();
    }

    public async Task<Result> DeleteBindingAsync(Guid userId, CancellationToken ct = default)
    {
        var settings = await LoadSettingsAsync(ct);
        if (!settings.IsSuccess || settings.Value is null)
        {
            return Result.Failure(settings.Error ?? "Failed to load settings.", settings.ErrorCode);
        }

        var bindings = settings.Value.LocalUserBindings ?? new List<LocalUserBinding>();
        var binding = bindings.FirstOrDefault(b => b.LocalUserId == userId);
        if (binding is not null)
        {
            bindings.Remove(binding);
            settings.Value.LocalUserBindings = bindings;
            var saveResult = await _settingsStore.SaveAsync(settings.Value, ct);
            if (!saveResult.IsSuccess)
            {
                return saveResult;
            }
        }

        return await RemoveUserSecretsAsync(userId, ct);
    }

    private async Task<Result> RemoveUserSecretsAsync(Guid userId, CancellationToken ct)
    {
        var tokenKey = $"{SecretKeyPrefix}{userId:N}";
        var passwordKey = $"{PasswordHashKeyPrefix}{userId:N}";

        var tokenRemove = await _secretStore.RemoveAsync(tokenKey, ct);
        if (!tokenRemove.IsSuccess)
        {
            _logger.LogWarning("Failed to remove sync token secret for user {UserId}", userId);
        }

        var passwordRemove = await _secretStore.RemoveAsync(passwordKey, ct);
        if (!passwordRemove.IsSuccess)
        {
            _logger.LogWarning("Failed to remove password hash secret for user {UserId}", userId);
        }

        return Result.Success();
    }

    public Task<Result<int>> MigrateFromJsonAsync(
        IReadOnlyList<LocalUser> jsonUsers,
        IReadOnlyList<LocalUserBinding> jsonBindings,
        CancellationToken ct = default)
    {
        // JsonLocalUserStore IS the JSON store — nothing to migrate.
        // This method exists for interface compatibility with SQLite migration path.
        return Task.FromResult(Result<int>.Success(0));
    }

    private async Task<Result<AppSettings>> LoadSettingsAsync(CancellationToken ct)
    {
        return await _settingsStore.LoadAsync(ct);
    }
}
