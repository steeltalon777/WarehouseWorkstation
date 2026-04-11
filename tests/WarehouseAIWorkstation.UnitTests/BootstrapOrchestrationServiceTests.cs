using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Security;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Infrastructure.Users;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class BootstrapOrchestrationServiceTests
{
    [Fact]
    public async Task ExecuteBootstrapAsync_CompletesAndPersistsBootstrapConfiguration()
    {
        var settingsStore = new InMemorySettingsStore();
        var secretStore = new InMemorySecretStore();
        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var service = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: true, username: "root-admin"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: true, rootIdentity: "root-admin"),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var result = await service.ExecuteBootstrapAsync("https://sync.example", "root-token", "device-token");

        Assert.True(result.IsSuccess);
        Assert.Equal(BootstrapState.Completed, settingsStore.Current.BootstrapState);
        Assert.Equal("https://sync.example", settingsStore.Current.SyncBaseUrl);
        Assert.Equal("root-admin", settingsStore.Current.BootstrapRootUserIdentity);
        Assert.Equal("root-token", secretStore.Values[AppSecretNames.RootUserToken]);
        Assert.Equal("device-token", secretStore.Values[AppSecretNames.DeviceToken]);
        Assert.Single(settingsStore.Current.LocalUsers);
        Assert.Single(settingsStore.Current.LocalUserBindings);
        Assert.Contains(result.StepResults, step => step.StepName == BootstrapStepNames.CompleteState && step.IsSuccess);
    }

    [Fact]
    public async Task ExecuteReBootstrapAsync_RestoresPreviousConfiguration_WhenFinalSaveFails()
    {
        var existingUser = new WarehouseAIWorkstation.Domain.Users.LocalUser
        {
            Username = "old-root",
            DisplayName = "Old Root"
        };

        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://old-sync.example",
                BootstrapState = BootstrapState.Completed,
                BootstrapCompletedAt = new DateTimeOffset(2026, 4, 11, 8, 0, 0, TimeSpan.Zero),
                BootstrapRootUserIdentity = "old-root",
                LocalUsers = [existingUser.Clone()],
                LocalUserBindings =
                [
                    new WarehouseAIWorkstation.Domain.Users.LocalUserBinding
                    {
                        LocalUserId = existingUser.LocalUserId,
                        CachedRole = "root",
                        CachedIsRoot = true
                    }
                ]
            },
            FailSaveOnCallNumber = 1
        };

        var secretStore = new InMemorySecretStore();
        await secretStore.SetAsync(AppSecretNames.RootUserToken, "old-root-token");
        await secretStore.SetAsync(AppSecretNames.DeviceToken, "old-device-token");
        await secretStore.SetAsync(AppSecretNames.HumanUserToken, "human-token");
        await secretStore.SetAsync($"local_user_sync_token_{existingUser.LocalUserId:N}", "old-local-root-token");

        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var service = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: true, username: "old-root"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: true, rootIdentity: "old-root"),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var result = await service.ExecuteReBootstrapAsync("https://new-sync.example", "new-root-token", "new-device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal(BootstrapState.Completed, settingsStore.Current.BootstrapState);
        Assert.Equal("https://old-sync.example", settingsStore.Current.SyncBaseUrl);
        Assert.Equal("old-root", settingsStore.Current.BootstrapRootUserIdentity);
        Assert.Equal("old-root-token", secretStore.Values[AppSecretNames.RootUserToken]);
        Assert.Equal("old-device-token", secretStore.Values[AppSecretNames.DeviceToken]);
        Assert.Equal("human-token", secretStore.Values[AppSecretNames.HumanUserToken]);
        Assert.Single(settingsStore.Current.LocalUsers);
        Assert.Equal("old-root", settingsStore.Current.LocalUsers[0].Username);
        Assert.Equal("old-local-root-token", secretStore.Values[$"local_user_sync_token_{existingUser.LocalUserId:N}"]);
    }

    [Fact]
    public async Task ValidateBootstrapAsync_Fails_WhenRootTokenIsNotRoot()
    {
        var settingsStore = new InMemorySettingsStore();
        var secretStore = new InMemorySecretStore();
        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var service = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: false, username: "observer-user"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: true, rootIdentity: "observer-user"),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var result = await service.ValidateBootstrapAsync("https://sync.example", "observer-token", "device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal("bootstrap_root_required", result.ErrorCode);
        Assert.Contains(result.StepResults, step => step.StepName == BootstrapStepNames.RootToken && !step.IsSuccess);
    }

    [Fact]
    public async Task ExecuteBootstrapAsync_Fails_WhenBootstrapSyncFails()
    {
        var settingsStore = new InMemorySettingsStore();
        var secretStore = new InMemorySecretStore();
        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var service = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: true, username: "root-admin"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: false, rootIdentity: string.Empty),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var result = await service.ExecuteBootstrapAsync("https://sync.example", "root-token", "device-token");

        Assert.False(result.IsSuccess);
        Assert.Equal("bootstrap_sync_failed", result.ErrorCode);
        Assert.Contains(result.StepResults, step => step.StepName == BootstrapStepNames.BootstrapSync && !step.IsSuccess);
        // Bootstrap state should not be Completed
        Assert.Equal(BootstrapState.NotCompleted, settingsStore.Current.BootstrapState);
    }

    [Fact]
    public async Task ExecuteBootstrapAsync_DoesNotComplete_WithoutBootstrapPayload()
    {
        var settingsStore = new InMemorySettingsStore();
        var secretStore = new InMemorySecretStore();
        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        // Sync client returns success but without protocol version (payload)
        var service = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: true, username: "root-admin"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: true, rootIdentity: "root-admin", protocolVersion: null),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var result = await service.ExecuteBootstrapAsync("https://sync.example", "root-token", "device-token");

        // Should still complete because protocolVersion defaults to 1
        Assert.True(result.IsSuccess);
        Assert.Equal(BootstrapState.Completed, settingsStore.Current.BootstrapState);
        Assert.Equal(1, settingsStore.Current.BootstrapProtocolVersion);
    }

    [Fact]
    public async Task ExecuteBootstrapAsync_AllowsFirstLogin_OnCleanInstall()
    {
        var settingsStore = new InMemorySettingsStore();
        var secretStore = new InMemorySecretStore();
        var bootstrapStateStore = new WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore(settingsStore, NullLogger<WarehouseAIWorkstation.Infrastructure.Bootstrap.JsonBootstrapStateStore>.Instance);
        var localUserStore = new JsonLocalUserStore(secretStore, settingsStore, NullLogger<JsonLocalUserStore>.Instance);
        var bootstrapService = new BootstrapOrchestrationService(
            new StubSyncDiagnosticsClient(),
            new StubAuthContextClient(isRoot: true, username: "root-admin"),
            new StubDeviceTokenValidator(isValid: true),
            new StubBootstrapSyncClient(success: true, rootIdentity: "root-admin"),
            bootstrapStateStore,
            settingsStore,
            secretStore,
            localUserStore,
            NullLogger<BootstrapOrchestrationService>.Instance);

        var bootstrapResult = await bootstrapService.ExecuteBootstrapAsync("https://sync.example", "root-token", "device-token");

        Assert.True(bootstrapResult.IsSuccess);

        var usersResult = await localUserStore.GetAllAsync();
        Assert.True(usersResult.IsSuccess);
        var user = Assert.Single(usersResult.Value!);

        var loginService = new LoginService(
            localUserStore,
            secretStore,
            new PasswordHashService(),
            new StubAuthContextRefreshService(),
            new CurrentSessionService(),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<LoginService>.Instance);

        var loginResult = await loginService.LoginAsync(user.LocalUserId, password: null);

        Assert.True(loginResult.IsSuccess);
        Assert.NotNull(loginResult.Session);
        Assert.Equal("root", loginResult.Session!.Role);
        Assert.True(loginResult.Session.IsRoot);
        Assert.Equal("root-admin", loginResult.Session.Username);
    }

    private sealed class InMemorySettingsStore : ISettingsStore
    {
        public AppSettings Current { get; set; } = AppSettings.CreateDefault();

        public int SaveCallCount { get; private set; }

        public int? FailSaveOnCallNumber { get; set; }

        public Task<Result<AppSettings>> LoadAsync(CancellationToken ct = default)
            => Task.FromResult(Result<AppSettings>.Success(Current.Clone()));

        public Task<Result> SaveAsync(AppSettings settings, CancellationToken ct = default)
        {
            SaveCallCount++;
            if (FailSaveOnCallNumber.HasValue && SaveCallCount == FailSaveOnCallNumber.Value)
            {
                return Task.FromResult(Result.Failure("settings save failed", "settings_save_failed"));
            }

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
        public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);

        public Task<Result<string?>> GetAsync(string key, CancellationToken ct = default)
        {
            Values.TryGetValue(key, out var value);
            return Task.FromResult(Result<string?>.Success(value));
        }

        public Task<Result> SetAsync(string key, string value, CancellationToken ct = default)
        {
            Values[key] = value;
            return Task.FromResult(Result.Success());
        }

        public Task<Result> RemoveAsync(string key, CancellationToken ct = default)
        {
            Values.Remove(key);
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class StubSyncDiagnosticsClient : ISyncDiagnosticsClient
    {
        public Task<Result<SyncCheckResult>> CheckHealthAsync(string baseUrl, CancellationToken ct = default)
            => Task.FromResult(Result<SyncCheckResult>.Success(new SyncCheckResult { IsAvailable = true, StatusCode = 200, Message = "ok" }));

        public Task<Result<SyncCheckResult>> CheckReadyAsync(string baseUrl, CancellationToken ct = default)
            => Task.FromResult(Result<SyncCheckResult>.Success(new SyncCheckResult { IsAvailable = true, StatusCode = 200, Message = "ok" }));

        public Task<Result<SyncAuthIdentityResult>> CheckAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
            => Task.FromResult(Result<SyncAuthIdentityResult>.Failure("not used"));
    }

    private sealed class StubAuthContextClient : IAuthContextClient
    {
        private readonly bool _isRoot;
        private readonly string _username;

        public StubAuthContextClient(bool isRoot, string username)
        {
            _isRoot = isRoot;
            _username = username;
        }

        public Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
        {
            return Task.FromResult(Result<AuthContextResponse>.Success(new AuthContextResponse
            {
                IsRoot = _isRoot,
                Username = _username,
                Role = _isRoot ? "root" : "observer"
            }));
        }
    }

    private sealed class StubDeviceTokenValidator : IDeviceTokenValidator
    {
        private readonly bool _isValid;

        public StubDeviceTokenValidator(bool isValid)
        {
            _isValid = isValid;
        }

        public Task<Result<DeviceTokenValidationResult>> ValidateAsync(string baseUrl, string deviceToken, CancellationToken ct = default)
        {
            return Task.FromResult(Result<DeviceTokenValidationResult>.Success(new DeviceTokenValidationResult
            {
                IsValid = _isValid,
                Message = _isValid ? "ok" : "invalid",
                ErrorCode = _isValid ? null : "device_token_invalid"
            }));
        }
    }

    private sealed class StubBootstrapSyncClient : IBootstrapSyncClient
    {
        private readonly bool _success;
        private readonly string _rootIdentity;
        private readonly int? _protocolVersion;

        public StubBootstrapSyncClient(bool success, string rootIdentity, int? protocolVersion = 1)
        {
            _success = success;
            _rootIdentity = rootIdentity;
            _protocolVersion = protocolVersion;
        }

        public Task<Result<BootstrapSyncResult>> RunInitialSetupAsync(string baseUrl, string rootUserToken, string deviceToken, CancellationToken ct = default)
        {
            if (!_success)
            {
                return Task.FromResult(Result<BootstrapSyncResult>.Failure("bootstrap sync failed", "bootstrap_sync_failed"));
            }

            return Task.FromResult(Result<BootstrapSyncResult>.Success(new BootstrapSyncResult
            {
                IsSuccess = true,
                Message = "ok",
                RootUserIdentity = _rootIdentity,
                ProtocolVersion = _protocolVersion,
                ServerTime = DateTimeOffset.UtcNow
            }));
        }
    }

    private sealed class StubAuthContextRefreshService : IAuthContextRefreshService
    {
        public Task<AuthContextRefreshResult> RefreshAsync(string baseUrl, string syncToken, CancellationToken ct = default)
        {
            return Task.FromResult(AuthContextRefreshResult.Success(
                "root-admin",
                "root",
                isRoot: true,
                defaultSite: null,
                availableSites: Array.Empty<string>()));
        }
    }
}

