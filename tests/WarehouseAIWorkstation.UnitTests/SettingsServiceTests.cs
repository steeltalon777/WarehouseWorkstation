using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class SettingsServiceTests
{
    [Fact]
    public async Task SaveAsync_PreservesLocalUsersAndBindings()
    {
        var existingUser = new LocalUser
        {
            Username = "root-admin",
            DisplayName = "Root Admin"
        };

        var existingBinding = new LocalUserBinding
        {
            LocalUserId = existingUser.LocalUserId,
            CachedRole = "root",
            CachedIsRoot = true
        };

        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example",
                LocalUsers = [existingUser.Clone()],
                LocalUserBindings = [existingBinding.Clone()]
            }
        };

        var secretStore = new InMemorySecretStore();
        var service = new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance);

        var result = await service.SaveAsync(
            new AppSettings
            {
                AiProviderType = "OpenAI-Compatible",
                AiBaseUrl = "https://ai.example",
                AiModel = "gpt-4.1-mini"
            },
            new SecretSettings());

        Assert.True(result.IsSuccess);
        var savedUser = Assert.Single(settingsStore.Current.LocalUsers);
        var savedBinding = Assert.Single(settingsStore.Current.LocalUserBindings);
        Assert.Equal(existingUser.LocalUserId, savedUser.LocalUserId);
        Assert.Equal(existingUser.Username, savedUser.Username);
        Assert.Equal(existingBinding.LocalUserId, savedBinding.LocalUserId);
        Assert.Equal("gpt-4.1-mini", settingsStore.Current.AiModel);
    }

    [Fact]
    public async Task ResetToDefaultsAsync_PreservesLocalUsersAndBindings()
    {
        var existingUser = new LocalUser
        {
            Username = "root-admin",
            DisplayName = "Root Admin"
        };

        var existingBinding = new LocalUserBinding
        {
            LocalUserId = existingUser.LocalUserId,
            CachedRole = "root",
            CachedIsRoot = true
        };

        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example",
                BootstrapRootUserIdentity = "root-admin",
                LocalUsers = [existingUser.Clone()],
                LocalUserBindings = [existingBinding.Clone()]
            }
        };

        var secretStore = new InMemorySecretStore();
        var service = new SettingsService(settingsStore, secretStore, NullLogger<SettingsService>.Instance);

        var result = await service.ResetToDefaultsAsync();

        Assert.True(result.IsSuccess);
        var savedUser = Assert.Single(settingsStore.Current.LocalUsers);
        var savedBinding = Assert.Single(settingsStore.Current.LocalUserBindings);
        Assert.Equal(existingUser.LocalUserId, savedUser.LocalUserId);
        Assert.Equal(existingBinding.LocalUserId, savedBinding.LocalUserId);
        Assert.Equal("root-admin", settingsStore.Current.BootstrapRootUserIdentity);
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
