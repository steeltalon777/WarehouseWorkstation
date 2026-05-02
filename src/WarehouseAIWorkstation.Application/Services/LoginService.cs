using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class LoginService : ILoginService
{
    private readonly ILocalUserStore _localUserStore;
    private readonly ISecretStore _secretStore;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IAuthContextRefreshService _authContextRefreshService;
    private readonly ICurrentSessionService _currentSessionService;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<LoginService> _logger;

    private const string PasswordHashKeyPrefix = "local_user_password_hash_";

    public LoginService(
        ILocalUserStore localUserStore,
        ISecretStore secretStore,
        IPasswordHashService passwordHashService,
        IAuthContextRefreshService authContextRefreshService,
        ICurrentSessionService currentSessionService,
        ISettingsService settingsService,
        ILogger<LoginService> logger)
    {
        _localUserStore = localUserStore;
        _secretStore = secretStore;
        _passwordHashService = passwordHashService;
        _authContextRefreshService = authContextRefreshService;
        _currentSessionService = currentSessionService;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<LoginResult> LoginAsync(
        Guid userId,
        string? password,
        CancellationToken ct = default)
    {
        var userResult = await _localUserStore.GetByIdAsync(userId, ct);
        if (!userResult.IsSuccess || userResult.Value is null)
        {
            return LoginResult.Failure("Пользователь не найден.", "login_user_not_found");
        }

        var user = userResult.Value;
        return await LoginInternalAsync(user, password, ct);
    }

    public async Task<LoginResult> LoginByUsernameAsync(
        string username,
        string password,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return LoginResult.Failure("Введите логин.", "login_username_required");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return LoginResult.Failure("Введите пароль.", "login_password_required");
        }

        var userResult = await _localUserStore.GetByUsernameAsync(username.Trim(), ct);
        if (!userResult.IsSuccess || userResult.Value is null)
        {
            return LoginResult.Failure("Пользователь не найден.", "login_user_not_found");
        }

        var user = userResult.Value;
        return await LoginInternalAsync(user, password, ct);
    }

    private async Task<LoginResult> LoginInternalAsync(LocalUser user, string? password, CancellationToken ct)
    {
        if (!user.IsActive)
        {
            return LoginResult.Failure("Пользователь неактивен.", "login_user_inactive");
        }

        // 2. Verify local password if set
        if (user.HasLocalPassword)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return LoginResult.Failure("Требуется пароль.", "login_password_required");
            }

            var hashKey = $"{PasswordHashKeyPrefix}{user.LocalUserId:N}";
            var hashResult = await _secretStore.GetAsync(hashKey, ct);
            if (!hashResult.IsSuccess || string.IsNullOrWhiteSpace(hashResult.Value))
            {
                _logger.LogWarning("User {UserId} has local password flag but no hash stored.", user.LocalUserId);
                return LoginResult.Failure("Ошибка проверки пароля.", "login_password_hash_missing");
            }

            var verifyResult = _passwordHashService.Verify(password!, hashResult.Value!);
            if (!verifyResult.IsSuccess)
            {
                _logger.LogWarning("Password verification failed for user {UserId}: {Error}", user.LocalUserId, verifyResult.Error);
                return LoginResult.Failure("Неверный пароль.", "login_password_invalid");
            }

            if (!verifyResult.Value)
            {
                return LoginResult.Failure("Неверный пароль.", "login_password_invalid");
            }
        }

        // 3. Load binding and sync token
        var bindingResult = await _localUserStore.GetBindingAsync(user.LocalUserId, ct);
        if (!bindingResult.IsSuccess || bindingResult.Value is null || string.IsNullOrWhiteSpace(bindingResult.Value.EncryptedSyncToken))
        {
            return LoginResult.Failure("Sync-токен не настроен для этого пользователя.", "login_sync_token_missing");
        }

        var syncToken = bindingResult.Value.EncryptedSyncToken;

        // 4. Refresh auth context
        var settingsResult = await _settingsService.LoadAsync(ct);
        if (!settingsResult.IsSuccess || settingsResult.Value is null || string.IsNullOrWhiteSpace(settingsResult.Value.SyncBaseUrl))
        {
            return LoginResult.Failure("SyncServer URL не настроен.", "login_sync_url_missing");
        }

        var syncBaseUrl = settingsResult.Value.SyncBaseUrl;
        var authResult = await _authContextRefreshService.RefreshAsync(syncBaseUrl, syncToken, ct);
        if (!authResult.IsSuccess)
        {
            _logger.LogWarning(
                "Auth context refresh failed for user {UserId}: ErrorCode={ErrorCode}, Error={Error}",
                user.LocalUserId,
                authResult.ErrorCode,
                authResult.Error);

            // Update token status
            bindingResult.Value.TokenStatus = authResult.TokenStatus;
            await _localUserStore.SaveBindingAsync(bindingResult.Value, ct);

            return LoginResult.Failure(authResult.Error ?? "Ошибка проверки сервера.", authResult.ErrorCode ?? "login_auth_context_failed");
        }

        // 5. Update binding with fresh auth context
        bindingResult.Value.TokenStatus = authResult.TokenStatus;
        bindingResult.Value.CachedRole = authResult.Role;
        bindingResult.Value.CachedIsRoot = authResult.IsRoot;
        bindingResult.Value.CachedDefaultSite = authResult.DefaultSite;
        bindingResult.Value.CachedAvailableSitesSummary = authResult.AvailableSites.Count > 0
            ? string.Join(", ", authResult.AvailableSites)
            : null;
        bindingResult.Value.LastAuthContextAt = DateTimeOffset.UtcNow;
        await _localUserStore.SaveBindingAsync(bindingResult.Value, ct);

        // 6. Update user last login
        user.LastLoginAt = DateTimeOffset.UtcNow;
        await _localUserStore.SaveAsync(user, ct);

        // 7. Create session
        var session = new LocalSession
        {
            LocalUserId = user.LocalUserId,
            DisplayName = user.DisplayName,
            Username = authResult.Username ?? user.Username,
            Role = authResult.Role,
            IsRoot = authResult.IsRoot,
            SiteContextSummary = authResult.DefaultSite,
            TokenStatus = authResult.TokenStatus,
            LoggedInAt = DateTimeOffset.UtcNow,
            AuthContextRefreshedAt = DateTimeOffset.UtcNow
        };

        _currentSessionService.SetSession(session);

        _logger.LogInformation(
            "User {UserId} ({DisplayName}) logged in successfully. Role={Role}, IsRoot={IsRoot}",
            user.LocalUserId,
            user.DisplayName,
            authResult.Role,
            authResult.IsRoot);

        return LoginResult.Success(session);
    }
}
