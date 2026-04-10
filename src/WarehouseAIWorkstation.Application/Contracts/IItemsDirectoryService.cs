using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IItemsDirectoryService
{
    Task<Result<IReadOnlyList<DirectoryItem>>> GetItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<Result<DirectoryItem>> SaveItemAsync(DirectoryItem item, CancellationToken ct = default);

    Task<Result> DeactivateItemAsync(string itemId, CancellationToken ct = default);

    Task<Result<int>> DeleteInactiveItemsAsync(IReadOnlyList<string> itemIds, CancellationToken ct = default);
}
