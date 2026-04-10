using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IReadOnlyDirectoryToolService
{
    Task<Result<ToolInvocationResult>> GetAuthContextAsync(CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> SearchItemsAsync(string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> SearchCategoriesAsync(string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> GetCategoryItemsAsync(int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> GetCategoryChildrenAsync(int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> GetCategoryParentChainAsync(int categoryId, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> ListUnitsAsync(string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default);

    Task<Result<ToolInvocationResult>> ListSitesAsync(bool? isActive, CancellationToken ct = default);
}
