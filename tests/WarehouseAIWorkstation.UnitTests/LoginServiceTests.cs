using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Security;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Infrastructure.Users;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class LoginServiceTests
{
    [Fact]
    public async Task LoginByUsernameAsync_Success_ReturnsSession()
    {
        var (service, _, userId) = CreateLoginServiceForUsernameLogin(password: "secret-123", authSuccess: true);

        var result = await service.LoginByUsernameAsync("root-admin", "secret-123");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Session);
        Assert.Equal(userId, result.Session!.LocalUserId);
        Assert.Equal("root-admin", result.Session.Username);
    }

    [Fact]
    public async Task LoginByUsernameAsync_WrongPassword_ReturnsFailure()
    {
        var (service, _, _) = CreateLoginServiceForUsernameLogin(password: "secret-123", authSuccess: true);

        var result = await service.LoginByUsernameAsync("root-admin", "wrong-password");

        Assert.False(result.IsSuccess);
        Assert.Equal("login_password_invalid", result.ErrorCode);
    }

    [Fact]
    public async Task LoginAsync_PersistsDeniedTokenStatus_WhenAuthRefreshFails()
    {
        var (service, localUserStore, userId) = CreateLoginService(TokenStatus.Denied, "sync_unauthorized");

        var result = await service.LoginAsync(userId, password: null);

        Assert.False(result.IsSuccess);
        var bindingResult = await localUserStore.GetBindingAsync(userId);
        Assert.True(bindingResult.IsSuccess);
        Assert.NotNull(bindingResult.Value);
        Assert.Equal(TokenStatus.Denied, bindingResult.Value!.TokenStatus);
    }

    [Fact]
    public async Task LoginAsync_PersistsInvalidTokenStatus_WhenAuthRefreshFails()
    {
        var (service, localUserStore, userId) = CreateLoginService(TokenStatus.Invalid, "sync_invalid_token");

        var result = await service.LoginAsync(userId, password: null);

        Assert.False(result.IsSuccess);
        var bindingResult = await localUserStore.GetBindingAsync(userId);
        Assert.True(bindingResult.IsSuccess);
        Assert.NotNull(bindingResult.Value);
        Assert.Equal(TokenStatus.Invalid, bindingResult.Value!.TokenStatus);
    }

    private static (LoginService Service, JsonLocalUserStore LocalUserStore, Guid UserId) CreateLoginService(TokenStatus tokenStatus, string errorCode)
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example"
            }
        };

        var secretStore = new InMemorySecretStore();
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var user = new LocalUser
        {
            Username = "root-admin",
            DisplayName = "Root Admin"
        };

        localUserStore.SaveAsync(user).GetAwaiter().GetResult();
        localUserStore.SaveBindingAsync(new LocalUserBinding
        {
            LocalUserId = user.LocalUserId,
            EncryptedSyncToken = "root-token"
        }).GetAwaiter().GetResult();

        var service = new LoginService(
            localUserStore,
            secretStore,
            new PasswordHashService(),
            new StubAuthContextRefreshService(tokenStatus, errorCode),
            new CurrentSessionService(),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<LoginService>.Instance);

        return (service, localUserStore, user.LocalUserId);
    }

    private static (LoginService Service, JsonLocalUserStore LocalUserStore, Guid UserId) CreateLoginServiceForUsernameLogin(string password, bool authSuccess)
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example"
            }
        };

        var secretStore = new InMemorySecretStore();
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var passwordHashService = new PasswordHashService();

        var user = new LocalUser
        {
            Username = "root-admin",
            DisplayName = "Root Admin",
            HasLocalPassword = true
        };

        localUserStore.SaveAsync(user).GetAwaiter().GetResult();
        localUserStore.SaveBindingAsync(new LocalUserBinding
        {
            LocalUserId = user.LocalUserId,
            EncryptedSyncToken = "root-token"
        }).GetAwaiter().GetResult();

        var hash = passwordHashService.Hash(password);
        if (!hash.IsSuccess || string.IsNullOrWhiteSpace(hash.Value))
        {
            throw new InvalidOperationException("Failed to hash test password");
        }

        secretStore.SetAsync($"local_user_password_hash_{user.LocalUserId:N}", hash.Value!).GetAwaiter().GetResult();

        var service = new LoginService(
            localUserStore,
            secretStore,
            passwordHashService,
            authSuccess ? new StubSuccessfulAuthContextRefreshService() : new StubAuthContextRefreshService(TokenStatus.Error, "sync_error"),
            new CurrentSessionService(),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<LoginService>.Instance);

        return (service, localUserStore, user.LocalUserId);
    }

    private sealed class StubAuthContextRefreshService : IAuthContextRefreshService
    {
        private readonly TokenStatus _tokenStatus;
        private readonly string _errorCode;

        public StubAuthContextRefreshService(TokenStatus tokenStatus, string errorCode)
        {
            _tokenStatus = tokenStatus;
            _errorCode = errorCode;
        }

        public Task<AuthContextRefreshResult> RefreshAsync(string baseUrl, string syncToken, CancellationToken ct = default)
        {
            return Task.FromResult(AuthContextRefreshResult.Failure(
                "refresh failed",
                _errorCode,
                _tokenStatus));
        }
    }

    private sealed class StubSuccessfulAuthContextRefreshService : IAuthContextRefreshService
    {
        public Task<AuthContextRefreshResult> RefreshAsync(string baseUrl, string syncToken, CancellationToken ct = default)
        {
            return Task.FromResult(AuthContextRefreshResult.Success(
                username: "root-admin",
                role: "root",
                isRoot: true,
                defaultSite: "Main",
                availableSites: ["Main"]));
        }
    }

    private sealed class InMemorySettingsStore : ISettingsStore
    {
        public AppSettings Current { get; set; } = AppSettings.CreateDefault();

        public Task<Result<AppSettings>> LoadAsync(CancellationToken ct = default)
            => Task.FromResult(Result<AppSettings>.Success(Current.Clone()));

        public Task<Result> SaveAsync(AppSettings settings, CancellationToken ct = default)
        {
            Current = settings.Clone();
            return Task.FromResult(Result.Success());
        }

        public Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken ct = default)
        {
            Current = AppSettings.CreateDefault();
            return Task.FromResult(Result<AppSettings>.Success(Current.Clone()));
        }
    }

    private sealed class InMemorySecretStore : ISecretStore
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

        public Task<Result<string?>> GetAsync(string key, CancellationToken ct = default)
        {
            _values.TryGetValue(key, out var value);
            return Task.FromResult(Result<string?>.Success(value));
        }

        public Task<Result> SetAsync(string key, string value, CancellationToken ct = default)
        {
            _values[key] = value;
            return Task.FromResult(Result.Success());
        }

        public Task<Result> RemoveAsync(string key, CancellationToken ct = default)
        {
            _values.Remove(key);
            return Task.FromResult(Result.Success());
        }
    }
}
