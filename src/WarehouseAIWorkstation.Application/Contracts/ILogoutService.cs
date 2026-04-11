using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Handles logout workflow.
/// </summary>
public interface ILogoutService
{
    Task<Result> LogoutAsync(CancellationToken ct = default);
}
