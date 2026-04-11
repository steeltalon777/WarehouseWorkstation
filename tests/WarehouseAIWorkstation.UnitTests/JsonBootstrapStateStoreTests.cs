using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Bootstrap;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class JsonBootstrapStateStoreTests
{
    [Fact]
    public async Task SaveAsync_WritesBootstrapMetadataIntoSettingsStore()
    {
        var settingsStore = new InMemorySettingsStore();
        var bootstrapStore = new JsonBootstrapStateStore(settingsStore, NullLogger<JsonBootstrapStateStore>.Instance);

        var result = await bootstrapStore.SaveAsync(new BootstrapConfig
        {
            State = BootstrapState.Completed,
            SyncServerUrl = "https://sync.example",
            CompletedAt = new DateTimeOffset(2026, 4, 11, 10, 0, 0, TimeSpan.Zero),
            RootUserIdentity = "root-admin",
            ProtocolVersion = 2
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(BootstrapState.Completed, settingsStore.Current.BootstrapState);
        Assert.Equal("https://sync.example", settingsStore.Current.SyncBaseUrl);
        Assert.Equal("root-admin", settingsStore.Current.BootstrapRootUserIdentity);
        Assert.Equal(2, settingsStore.Current.BootstrapProtocolVersion);
    }

    [Fact]
    public async Task LoadAsync_ReadsBootstrapMetadataFromSettingsStore()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example",
                BootstrapState = BootstrapState.Completed,
                BootstrapCompletedAt = new DateTimeOffset(2026, 4, 11, 11, 0, 0, TimeSpan.Zero),
                BootstrapRootUserIdentity = "root-admin",
                BootstrapProtocolVersion = 3
            }
        };

        var bootstrapStore = new JsonBootstrapStateStore(settingsStore, NullLogger<JsonBootstrapStateStore>.Instance);

        var result = await bootstrapStore.LoadAsync();

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(BootstrapState.Completed, result.Value!.State);
        Assert.Equal("https://sync.example", result.Value.SyncServerUrl);
        Assert.Equal("root-admin", result.Value.RootUserIdentity);
        Assert.Equal(3, result.Value.ProtocolVersion);
    }

    [Fact]
    public async Task ResetAsync_ClearsBootstrapFlags_ButPreservesSyncServerUrl()
    {
        var settingsStore = new InMemorySettingsStore
        {
            Current = new AppSettings
            {
                SyncBaseUrl = "https://sync.example",
                BootstrapState = BootstrapState.Completed,
                BootstrapCompletedAt = new DateTimeOffset(2026, 4, 11, 12, 0, 0, TimeSpan.Zero),
                BootstrapRootUserIdentity = "root-admin",
                BootstrapProtocolVersion = 7
            }
        };

        var bootstrapStore = new JsonBootstrapStateStore(settingsStore, NullLogger<JsonBootstrapStateStore>.Instance);

        var result = await bootstrapStore.ResetAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(BootstrapState.NotCompleted, settingsStore.Current.BootstrapState);
        Assert.Equal("https://sync.example", settingsStore.Current.SyncBaseUrl);
        Assert.Null(settingsStore.Current.BootstrapCompletedAt);
        Assert.Null(settingsStore.Current.BootstrapRootUserIdentity);
        Assert.Equal(7, settingsStore.Current.BootstrapProtocolVersion);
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
}
