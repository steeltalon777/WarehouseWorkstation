using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class StartupFlowResolverTests
{
    [Fact]
    public async Task ResolveAsync_ReturnsShell_WhenBootstrapCompleted()
    {
        var resolver = new StartupFlowResolver(
            new StubBootstrapStateStore(Result<BootstrapConfig>.Success(new BootstrapConfig
            {
                State = BootstrapState.Completed,
                SyncServerUrl = "https://sync.example"
            })),
            NullLogger<StartupFlowResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.Equal(StartupFlowTarget.Shell, result);
    }

    [Fact]
    public async Task ResolveAsync_ReturnsBootstrapWizard_WhenStateLoadFails()
    {
        var resolver = new StartupFlowResolver(
            new StubBootstrapStateStore(Result<BootstrapConfig>.Failure("boom", "bootstrap_load_failed")),
            NullLogger<StartupFlowResolver>.Instance);

        var result = await resolver.ResolveAsync();

        Assert.Equal(StartupFlowTarget.BootstrapWizard, result);
    }

    private sealed class StubBootstrapStateStore : IBootstrapStateStore
    {
        private readonly Result<BootstrapConfig> _loadResult;

        public StubBootstrapStateStore(Result<BootstrapConfig> loadResult)
        {
            _loadResult = loadResult;
        }

        public Task<Result<BootstrapConfig>> LoadAsync(CancellationToken ct = default) => Task.FromResult(_loadResult);

        public Task<Result> SaveAsync(BootstrapConfig config, CancellationToken ct = default) => Task.FromResult(Result.Success());

        public Task<Result> ResetAsync(CancellationToken ct = default) => Task.FromResult(Result.Success());
    }
}
