using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Determines whether the current context is eligible for re-bootstrap (root-only).
/// </summary>
public interface IRootEligibilityResolver
{
    Task<RootEligibilityResult> ResolveAsync(CancellationToken ct = default);
}
