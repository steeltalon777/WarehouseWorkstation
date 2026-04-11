using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IBootstrapOrchestrationService
{
    Task<BootstrapResult> ValidateBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default);

    Task<BootstrapResult> ExecuteBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default);

    Task<BootstrapResult> ExecuteReBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default);
}
