namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Result of a refresh operation.
/// </summary>
public enum RefreshResult
{
    Success,
    Partial,
    Failure
}

/// <summary>
/// Orchestrates dataset refresh operations with support for partial failures.
/// </summary>
public interface IRefreshOrchestrator
{
    Task<RefreshResult> RefreshAllAsync(CancellationToken ct = default);
    Task<RefreshResult> RefreshDatasetAsync(string datasetKey, CancellationToken ct = default);
    Task<bool> IsRefreshInProgressAsync(CancellationToken ct = default);
}
