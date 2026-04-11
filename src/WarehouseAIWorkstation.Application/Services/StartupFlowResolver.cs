using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Bootstrap;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class StartupFlowResolver : IStartupFlowResolver
{
    private readonly IBootstrapStateStore _bootstrapStateStore;
    private readonly ILogger<StartupFlowResolver> _logger;

    public StartupFlowResolver(
        IBootstrapStateStore bootstrapStateStore,
        ILogger<StartupFlowResolver> logger)
    {
        _bootstrapStateStore = bootstrapStateStore;
        _logger = logger;
    }

    public async Task<StartupFlowTarget> ResolveAsync(CancellationToken ct = default)
    {
        var stateResult = await _bootstrapStateStore.LoadAsync(ct);
        if (!stateResult.IsSuccess || stateResult.Value is null)
        {
            _logger.LogWarning(
                "Bootstrap state could not be loaded. Falling back to bootstrap wizard. ErrorCode={ErrorCode}, Error={Error}",
                stateResult.ErrorCode,
                stateResult.Error);
            return StartupFlowTarget.BootstrapWizard;
        }

        var target = stateResult.Value.IsCompleted
            ? StartupFlowTarget.Login
            : StartupFlowTarget.BootstrapWizard;

        _logger.LogInformation("Startup flow resolved. Target={Target}, BootstrapState={BootstrapState}", target, stateResult.Value.State);
        return target;
    }
}
