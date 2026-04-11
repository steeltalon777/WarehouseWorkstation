using WarehouseAIWorkstation.Application.Models;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IStartupFlowResolver
{
    Task<StartupFlowTarget> ResolveAsync(CancellationToken ct = default);
}
