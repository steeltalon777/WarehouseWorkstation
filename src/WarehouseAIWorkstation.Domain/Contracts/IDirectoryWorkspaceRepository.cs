using WarehouseAIWorkstation.Domain.Directory;

namespace WarehouseAIWorkstation.Domain.Contracts;

public interface IDirectoryWorkspaceRepository
{
    Task<int> GetItemCountAsync(CancellationToken ct = default);

    Task<int> GetCategoryCountAsync(CancellationToken ct = default);

    Task<int> GetUnitCountAsync(CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryItem>> SearchItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryCategory>> SearchCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryUnit>> SearchUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryItem>> GetAllItemsAsync(bool? isActive = null, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryCategory>> GetAllCategoriesAsync(bool? isActive = null, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryUnit>> GetAllUnitsAsync(bool? isActive = null, CancellationToken ct = default);

    Task<DirectoryItem?> GetItemByIdAsync(string id, CancellationToken ct = default);

    Task<DirectoryCategory?> GetCategoryByIdAsync(string id, CancellationToken ct = default);

    Task<DirectoryUnit?> GetUnitByIdAsync(string id, CancellationToken ct = default);

    Task ReplaceSnapshotAsync(IReadOnlyList<DirectoryItem> items, IReadOnlyList<DirectoryCategory> categories, IReadOnlyList<DirectoryUnit> units, DateTimeOffset syncedAt, CancellationToken ct = default);

    Task UpsertItemAsync(DirectoryItem item, DateTimeOffset syncedAt, CancellationToken ct = default);

    Task UpsertCategoryAsync(DirectoryCategory category, DateTimeOffset syncedAt, CancellationToken ct = default);

    Task UpsertUnitAsync(DirectoryUnit unit, DateTimeOffset syncedAt, CancellationToken ct = default);

    Task DeleteItemAsync(string id, CancellationToken ct = default);

    Task DeleteCategoryAsync(string id, CancellationToken ct = default);

    Task DeleteUnitAsync(string id, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryItem>> GetInactiveItemsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryCategory>> GetInactiveCategoriesAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default);

    Task<IReadOnlyList<DirectoryUnit>> GetInactiveUnitsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default);
}