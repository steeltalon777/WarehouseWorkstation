using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface ICategoriesDirectoryService
{
    Task<Result<IReadOnlyList<DirectoryCategory>>> GetCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default);

    Task<Result<DirectoryCategory>> SaveCategoryAsync(DirectoryCategory category, CancellationToken ct = default);

    Task<Result> DeactivateCategoryAsync(string categoryId, CancellationToken ct = default);

    Task<Result<int>> DeleteInactiveCategoriesAsync(IReadOnlyList<string> categoryIds, CancellationToken ct = default);
}
