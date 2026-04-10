using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public interface ICatalogReadClient
{
    Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<CatalogItemResponse>>> GetCategoryItemsAsync(string baseUrl, string userToken, int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryChildrenAsync(string baseUrl, string userToken, int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryParentChainAsync(string baseUrl, string userToken, int categoryId, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<SiteResponse>>> GetSitesAsync(string baseUrl, string userToken, bool? isActive, CancellationToken ct = default);
}
