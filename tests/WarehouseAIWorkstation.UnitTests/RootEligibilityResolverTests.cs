using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class RootEligibilityResolverTests
{
    [Fact]
    public async Task ResolveAsync_ReturnsAllowed_WhenRootTokenIsValid()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings { SyncBaseUrl = "https://sync.example" }
        };
        var secretStore = new InMemorySecretStore();
        await secretStore.SetAsync(AppSecretNames.RootUserToken, "valid-root-token");

        var resolver = new RootEligibilityResolver(
            secretStore,
            new StubAuthContextClient(isRoot: true, username: "root-admin"),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<RootEligibilityResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.True(result.IsAllowed);
        Assert.Equal(RootEligibilityState.Allowed, result.State);
        Assert.Equal("root-admin", result.Reason);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsDenied_WhenTokenIsNotRoot()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings { SyncBaseUrl = "https://sync.example" }
        };
        var secretStore = new InMemorySecretStore();
        await secretStore.SetAsync(AppSecretNames.RootUserToken, "observer-token");

        var resolver = new RootEligibilityResolver(
            secretStore,
            new StubAuthContextClient(isRoot: false, username: "observer"),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<RootEligibilityResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.False(result.IsAllowed);
        Assert.Equal(RootEligibilityState.Denied, result.State);
        Assert.Equal("root_token_not_root", result.ErrorCode);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsDenied_WhenSyncUrlIsMissing()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings { SyncBaseUrl = string.Empty }
        };
        var secretStore = new InMemorySecretStore();
        await secretStore.SetAsync(AppSecretNames.RootUserToken, "root-token");

        var resolver = new RootEligibilityResolver(
            secretStore,
            new StubAuthContextClient(isRoot: true, username: "root"),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<RootEligibilityResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.False(result.IsAllowed);
        Assert.Equal(RootEligibilityState.Denied, result.State);
        Assert.Equal("root_sync_url_missing", result.ErrorCode);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsDenied_WhenRootTokenIsMissing()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings { SyncBaseUrl = "https://sync.example" }
        };
        var secretStore = new InMemorySecretStore();

        var resolver = new RootEligibilityResolver(
            secretStore,
            new StubAuthContextClient(isRoot: true, username: "root"),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<RootEligibilityResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.False(result.IsAllowed);
        Assert.Equal(RootEligibilityState.Denied, result.State);
        Assert.Equal("root_token_missing", result.ErrorCode);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsError_WhenAuthContextFails()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings { SyncBaseUrl = "https://sync.example" }
        };
        var secretStore = new InMemorySecretStore();
        await secretStore.SetAsync(AppSecretNames.RootUserToken, "invalid-token");

        var resolver = new RootEligibilityResolver(
            secretStore,
            new StubAuthContextClient(throwsException: true),
            new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance),
            NullLogger<RootEligibilityResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.False(result.IsAllowed);
        Assert.Equal(RootEligibilityState.Error, result.State);
        Assert.Equal("root_eligibility_exception", result.ErrorCode);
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

    private sealed class StubAuthContextClient : IAuthContextClient
    {
        private readonly bool _isRoot;
        private readonly string _username;
        private readonly bool _throwsException;

        public StubAuthContextClient(bool isRoot, string username)
        {
            _isRoot = isRoot;
            _username = username;
            _throwsException = false;
        }

        public StubAuthContextClient(bool throwsException)
        {
            _isRoot = false;
            _username = string.Empty;
            _throwsException = throwsException;
        }

        public Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
        {
            if (_throwsException)
            {
                throw new InvalidOperationException("Auth context failure simulation.");
            }

            return Task.FromResult(Result<AuthContextResponse>.Success(new AuthContextResponse
            {
                IsRoot = _isRoot,
                Username = _username,
                Role = _isRoot ? "root" : "observer"
            }));
        }
    }
}
