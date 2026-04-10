using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IToolExecutor
{
    Task<Result<ToolInvocationResult>> ExecuteAsync(ToolInvocationRequest request, CancellationToken ct = default);
}
