using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public interface ICatalogAdminClient
{
    Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default);

    Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default);

    Task<Result<CatalogItemResponse>> CreateItemAsync(string baseUrl, string userToken, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result<CatalogItemResponse>> UpdateItemAsync(string baseUrl, string userToken, string itemId, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result> DeleteItemAsync(string baseUrl, string userToken, string itemId, string? siteId, CancellationToken ct = default);

    Task<Result<CategoryResponse>> CreateCategoryAsync(string baseUrl, string userToken, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result<CategoryResponse>> UpdateCategoryAsync(string baseUrl, string userToken, string categoryId, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result> DeleteCategoryAsync(string baseUrl, string userToken, string categoryId, string? siteId, CancellationToken ct = default);

    Task<Result<UnitResponse>> CreateUnitAsync(string baseUrl, string userToken, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result<UnitResponse>> UpdateUnitAsync(string baseUrl, string userToken, string unitId, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default);

    Task<Result> DeleteUnitAsync(string baseUrl, string userToken, string unitId, string? siteId, CancellationToken ct = default);

    // Batch operations
    Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchCreateItemsAsync(string baseUrl, string userToken, BatchItemCreateRequest request, string? siteId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchUpdateItemsAsync(string baseUrl, string userToken, BatchItemUpdateRequest request, string? siteId, CancellationToken ct = default);
    Task<Result<BatchOperationResult>> BatchDeactivateItemsAsync(string baseUrl, string userToken, BatchItemDeactivateRequest request, string? siteId, CancellationToken ct = default);
    Task<Result<BatchOperationResult>> BatchDeleteInactiveItemsAsync(string baseUrl, string userToken, BatchItemDeleteInactiveRequest request, string? siteId, CancellationToken ct = default);
    Task<Result<BatchPreviewResult>> PreviewItemsAsync(string baseUrl, string userToken, BatchPreviewRequest request, string? siteId, CancellationToken ct = default);

    // Sync
    Task<Result<SyncDeltaResponse>> GetSyncDeltaAsync(string baseUrl, string userToken, SyncDeltaRequest request, string? siteId, CancellationToken ct = default);
}