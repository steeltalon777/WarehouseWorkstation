using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IUnitsDirectoryService
{
    Task<Result<IReadOnlyList<DirectoryUnit>>> GetUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<Result<DirectoryUnit>> SaveUnitAsync(DirectoryUnit unit, CancellationToken ct = default);

    Task<Result> DeactivateUnitAsync(string unitId, CancellationToken ct = default);

    Task<Result<int>> DeleteInactiveUnitsAsync(IReadOnlyList<string> unitIds, CancellationToken ct = default);
}
