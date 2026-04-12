using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

public sealed class SqliteDirectoryWorkspaceRepository : RepositoryBase, IDirectoryWorkspaceRepository
{
    public SqliteDirectoryWorkspaceRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory)
    {
    }

    public Task<int> GetItemCountAsync(CancellationToken ct = default) => CountAsync("SELECT COUNT(*) FROM DirectoryWorkspaceItems WHERE IsDeleted = 0;", ct);

    public Task<int> GetCategoryCountAsync(CancellationToken ct = default) => CountAsync("SELECT COUNT(*) FROM DirectoryWorkspaceCategories WHERE IsDeleted = 0;", ct);

    public Task<int> GetUnitCountAsync(CancellationToken ct = default) => CountAsync("SELECT COUNT(*) FROM DirectoryWorkspaceUnits WHERE IsDeleted = 0;", ct);

    public Task<IReadOnlyList<DirectoryItem>> SearchItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var sql = @"
SELECT Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceItems
WHERE IsDeleted = 0
  AND (@searchName IS NULL OR Name LIKE '%' || @searchName || '%')
  AND (@searchSku IS NULL OR Sku LIKE '%' || @searchSku || '%')
  AND (@categoryId IS NULL OR CategoryId = @categoryId)
  AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE
LIMIT @pageSize OFFSET @offset;";

        return QueryAsync(
            sql,
            MapItem,
            ct,
            ("@searchName", NullIfWhiteSpace(searchName)),
            ("@searchSku", NullIfWhiteSpace(searchSku)),
            ("@categoryId", NullIfWhiteSpace(categoryId)),
            ("@isActive", ToNullableInt(isActive)),
            ("@pageSize", NormalizePageSize(pageSize)),
            ("@offset", NormalizeOffset(page, pageSize)));
    }

    public Task<IReadOnlyList<DirectoryCategory>> SearchCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var sql = @"
SELECT Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceCategories
WHERE IsDeleted = 0
  AND (@search IS NULL OR Name LIKE '%' || @search || '%')
  AND (@parentId IS NULL OR ParentId = @parentId)
  AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE
LIMIT @pageSize OFFSET @offset;";

        return QueryAsync(
            sql,
            MapCategory,
            ct,
            ("@search", NullIfWhiteSpace(search)),
            ("@parentId", NullIfWhiteSpace(parentId)),
            ("@isActive", ToNullableInt(isActive)),
            ("@pageSize", NormalizePageSize(pageSize)),
            ("@offset", NormalizeOffset(page, pageSize)));
    }

    public Task<IReadOnlyList<DirectoryUnit>> SearchUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default)
    {
        var sql = @"
SELECT Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceUnits
WHERE IsDeleted = 0
  AND (@searchName IS NULL OR Name LIKE '%' || @searchName || '%')
  AND (@searchSymbol IS NULL OR Symbol LIKE '%' || @searchSymbol || '%')
  AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE
LIMIT @pageSize OFFSET @offset;";

        return QueryAsync(
            sql,
            MapUnit,
            ct,
            ("@searchName", NullIfWhiteSpace(searchName)),
            ("@searchSymbol", NullIfWhiteSpace(searchSymbol)),
            ("@isActive", ToNullableInt(isActive)),
            ("@pageSize", NormalizePageSize(pageSize)),
            ("@offset", NormalizeOffset(page, pageSize)));
    }

    public Task<IReadOnlyList<DirectoryItem>> GetAllItemsAsync(bool? isActive = null, CancellationToken ct = default)
        => QueryAsync(
            @"SELECT Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceItems
WHERE IsDeleted = 0 AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE;",
            MapItem,
            ct,
            ("@isActive", ToNullableInt(isActive)));

    public Task<IReadOnlyList<DirectoryCategory>> GetAllCategoriesAsync(bool? isActive = null, CancellationToken ct = default)
        => QueryAsync(
            @"SELECT Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceCategories
WHERE IsDeleted = 0 AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE;",
            MapCategory,
            ct,
            ("@isActive", ToNullableInt(isActive)));

    public Task<IReadOnlyList<DirectoryUnit>> GetAllUnitsAsync(bool? isActive = null, CancellationToken ct = default)
        => QueryAsync(
            @"SELECT Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceUnits
WHERE IsDeleted = 0 AND (@isActive IS NULL OR IsActive = @isActive)
ORDER BY Name COLLATE NOCASE;",
            MapUnit,
            ct,
            ("@isActive", ToNullableInt(isActive)));

    public Task<DirectoryItem?> GetItemByIdAsync(string id, CancellationToken ct = default)
        => QueryFirstOrDefaultAsync(
            @"SELECT Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceItems WHERE Id = @id;",
            MapItem,
            ct,
            ("@id", id));

    public Task<DirectoryCategory?> GetCategoryByIdAsync(string id, CancellationToken ct = default)
        => QueryFirstOrDefaultAsync(
            @"SELECT Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceCategories WHERE Id = @id;",
            MapCategory,
            ct,
            ("@id", id));

    public Task<DirectoryUnit?> GetUnitByIdAsync(string id, CancellationToken ct = default)
        => QueryFirstOrDefaultAsync(
            @"SELECT Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt
FROM DirectoryWorkspaceUnits WHERE Id = @id;",
            MapUnit,
            ct,
            ("@id", id));

    public async Task ReplaceSnapshotAsync(IReadOnlyList<DirectoryItem> items, IReadOnlyList<DirectoryCategory> categories, IReadOnlyList<DirectoryUnit> units, DateTimeOffset syncedAt, CancellationToken ct = default)
    {
        await ExecuteInTransactionAsync<object?>(async (connection, transaction) =>
        {
            await DeleteAllAsync(connection, transaction, "DirectoryWorkspaceItems", ct);
            await DeleteAllAsync(connection, transaction, "DirectoryWorkspaceCategories", ct);
            await DeleteAllAsync(connection, transaction, "DirectoryWorkspaceUnits", ct);

            foreach (var item in items)
            {
                await UpsertItemAsync(connection, transaction, item, syncedAt, ct);
            }

            foreach (var category in categories)
            {
                await UpsertCategoryAsync(connection, transaction, category, syncedAt, ct);
            }

            foreach (var unit in units)
            {
                await UpsertUnitAsync(connection, transaction, unit, syncedAt, ct);
            }

            return null;
        }, ct);
    }

    public async Task UpsertItemAsync(DirectoryItem item, DateTimeOffset syncedAt, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO DirectoryWorkspaceItems
(Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @sku, @categoryId, @categoryName, @unitId, @unitName, @description, @isActive, @isDeleted, @lastSyncedAt);",
            cmd => ConfigureItemCommand(cmd, item, syncedAt),
            ct);
    }

    public async Task UpsertCategoryAsync(DirectoryCategory category, DateTimeOffset syncedAt, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO DirectoryWorkspaceCategories
(Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @code, @parentId, @parentName, @sortOrder, @isActive, @isDeleted, @lastSyncedAt);",
            cmd => ConfigureCategoryCommand(cmd, category, syncedAt),
            ct);
    }

    public async Task UpsertUnitAsync(DirectoryUnit unit, DateTimeOffset syncedAt, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO DirectoryWorkspaceUnits
(Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @symbol, @sortOrder, @isActive, @isDeleted, @lastSyncedAt);",
            cmd => ConfigureUnitCommand(cmd, unit, syncedAt),
            ct);
    }

    public async Task DeleteItemAsync(string id, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync("DELETE FROM DirectoryWorkspaceItems WHERE Id = @id;", cmd => cmd.Parameters.AddWithValue("@id", id), ct);
    }

    public async Task DeleteCategoryAsync(string id, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync("DELETE FROM DirectoryWorkspaceCategories WHERE Id = @id;", cmd => cmd.Parameters.AddWithValue("@id", id), ct);
    }

    public async Task DeleteUnitAsync(string id, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync("DELETE FROM DirectoryWorkspaceUnits WHERE Id = @id;", cmd => cmd.Parameters.AddWithValue("@id", id), ct);
    }

    public Task<IReadOnlyList<DirectoryItem>> GetInactiveItemsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default)
        => GetInactiveAsync(
            "SELECT Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt FROM DirectoryWorkspaceItems WHERE IsDeleted = 0 AND IsActive = 0",
            ids,
            MapItem,
            ct);

    public Task<IReadOnlyList<DirectoryCategory>> GetInactiveCategoriesAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default)
        => GetInactiveAsync(
            "SELECT Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt FROM DirectoryWorkspaceCategories WHERE IsDeleted = 0 AND IsActive = 0",
            ids,
            MapCategory,
            ct);

    public Task<IReadOnlyList<DirectoryUnit>> GetInactiveUnitsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default)
        => GetInactiveAsync(
            "SELECT Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt FROM DirectoryWorkspaceUnits WHERE IsDeleted = 0 AND IsActive = 0",
            ids,
            MapUnit,
            ct);

    private async Task<IReadOnlyList<T>> GetInactiveAsync<T>(string baseSql, IReadOnlyList<string>? ids, Func<SqliteDataReader, T> map, CancellationToken ct)
    {
        if (ids is null || ids.Count == 0)
        {
            return await QueryAsync(baseSql + " ORDER BY Name COLLATE NOCASE;", map, ct);
        }

        var filters = ids.Select((_, index) => $"@id{index}").ToArray();
        var sql = baseSql + $" AND Id IN ({string.Join(",", filters)}) ORDER BY Name COLLATE NOCASE;";
        var parameters = ids.Select((id, index) => ($"@id{index}", (object?)id)).ToArray();
        return await QueryAsync(sql, map, ct, parameters);
    }

    private static async Task DeleteAllAsync(SqliteConnection connection, SqliteTransaction transaction, string tableName, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"DELETE FROM {tableName};";
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task UpsertItemAsync(SqliteConnection connection, SqliteTransaction transaction, DirectoryItem item, DateTimeOffset syncedAt, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"INSERT OR REPLACE INTO DirectoryWorkspaceItems
(Id, Name, Sku, CategoryId, CategoryName, UnitId, UnitName, Description, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @sku, @categoryId, @categoryName, @unitId, @unitName, @description, @isActive, @isDeleted, @lastSyncedAt);";
        ConfigureItemCommand(command, item, syncedAt);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task UpsertCategoryAsync(SqliteConnection connection, SqliteTransaction transaction, DirectoryCategory category, DateTimeOffset syncedAt, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"INSERT OR REPLACE INTO DirectoryWorkspaceCategories
(Id, Name, Code, ParentId, ParentName, SortOrder, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @code, @parentId, @parentName, @sortOrder, @isActive, @isDeleted, @lastSyncedAt);";
        ConfigureCategoryCommand(command, category, syncedAt);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task UpsertUnitAsync(SqliteConnection connection, SqliteTransaction transaction, DirectoryUnit unit, DateTimeOffset syncedAt, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"INSERT OR REPLACE INTO DirectoryWorkspaceUnits
(Id, Name, Symbol, SortOrder, IsActive, IsDeleted, LastSyncedAt)
VALUES (@id, @name, @symbol, @sortOrder, @isActive, @isDeleted, @lastSyncedAt);";
        ConfigureUnitCommand(command, unit, syncedAt);
        await command.ExecuteNonQueryAsync(ct);
    }

    private async Task<int> CountAsync(string sql, CancellationToken ct)
    {
        var result = await QueryFirstOrDefaultAsync(sql, reader => reader.GetInt32(0), ct);
        return result;
    }

    private static void ConfigureItemCommand(SqliteCommand cmd, DirectoryItem item, DateTimeOffset syncedAt)
    {
        cmd.Parameters.AddWithValue("@id", item.Id);
        cmd.Parameters.AddWithValue("@name", item.Name);
        cmd.Parameters.AddWithValue("@sku", (object?)NullIfWhiteSpace(item.Sku) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@categoryId", (object?)NullIfWhiteSpace(item.CategoryId) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@categoryName", (object?)NullIfWhiteSpace(item.CategoryName) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@unitId", (object?)NullIfWhiteSpace(item.UnitId) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@unitName", (object?)NullIfWhiteSpace(item.UnitName) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@description", (object?)NullIfWhiteSpace(item.Description) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@isActive", item.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@isDeleted", item.IsDeleted ? 1 : 0);
        cmd.Parameters.AddWithValue("@lastSyncedAt", syncedAt.ToString("O"));
    }

    private static void ConfigureCategoryCommand(SqliteCommand cmd, DirectoryCategory category, DateTimeOffset syncedAt)
    {
        cmd.Parameters.AddWithValue("@id", category.Id);
        cmd.Parameters.AddWithValue("@name", category.Name);
        cmd.Parameters.AddWithValue("@code", (object?)NullIfWhiteSpace(category.Code) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@parentId", (object?)NullIfWhiteSpace(category.ParentId) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@parentName", (object?)NullIfWhiteSpace(category.ParentName) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@sortOrder", category.SortOrder);
        cmd.Parameters.AddWithValue("@isActive", category.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@isDeleted", category.IsDeleted ? 1 : 0);
        cmd.Parameters.AddWithValue("@lastSyncedAt", syncedAt.ToString("O"));
    }

    private static void ConfigureUnitCommand(SqliteCommand cmd, DirectoryUnit unit, DateTimeOffset syncedAt)
    {
        cmd.Parameters.AddWithValue("@id", unit.Id);
        cmd.Parameters.AddWithValue("@name", unit.Name);
        cmd.Parameters.AddWithValue("@symbol", (object?)NullIfWhiteSpace(unit.Symbol) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@sortOrder", unit.SortOrder);
        cmd.Parameters.AddWithValue("@isActive", unit.IsActive ? 1 : 0);
        cmd.Parameters.AddWithValue("@isDeleted", unit.IsDeleted ? 1 : 0);
        cmd.Parameters.AddWithValue("@lastSyncedAt", syncedAt.ToString("O"));
    }

    private static DirectoryItem MapItem(SqliteDataReader reader)
    {
        return new DirectoryItem
        {
            Id = reader.GetString(0),
            Name = reader.GetString(1),
            Sku = reader.IsDBNull(2) ? null : reader.GetString(2),
            CategoryId = reader.IsDBNull(3) ? null : reader.GetString(3),
            CategoryName = reader.IsDBNull(4) ? null : reader.GetString(4),
            UnitId = reader.IsDBNull(5) ? null : reader.GetString(5),
            UnitName = reader.IsDBNull(6) ? null : reader.GetString(6),
            Description = reader.IsDBNull(7) ? null : reader.GetString(7),
            IsActive = reader.GetInt32(8) != 0,
            IsDeleted = reader.GetInt32(9) != 0
        };
    }

    private static DirectoryCategory MapCategory(SqliteDataReader reader)
    {
        return new DirectoryCategory
        {
            Id = reader.GetString(0),
            Name = reader.GetString(1),
            Code = reader.IsDBNull(2) ? null : reader.GetString(2),
            ParentId = reader.IsDBNull(3) ? null : reader.GetString(3),
            ParentName = reader.IsDBNull(4) ? null : reader.GetString(4),
            SortOrder = reader.GetInt32(5),
            IsActive = reader.GetInt32(6) != 0,
            IsDeleted = reader.GetInt32(7) != 0
        };
    }

    private static DirectoryUnit MapUnit(SqliteDataReader reader)
    {
        return new DirectoryUnit
        {
            Id = reader.GetString(0),
            Name = reader.GetString(1),
            Symbol = reader.IsDBNull(2) ? null : reader.GetString(2),
            SortOrder = reader.GetInt32(3),
            IsActive = reader.GetInt32(4) != 0,
            IsDeleted = reader.GetInt32(5) != 0
        };
    }

    private static string? NullIfWhiteSpace(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static object? ToNullableInt(bool? flag) => flag.HasValue ? (flag.Value ? 1 : 0) : DBNull.Value;

    private static int NormalizePageSize(int pageSize) => pageSize <= 0 ? 50 : pageSize;

    private static int NormalizeOffset(int page, int pageSize) => Math.Max(page - 1, 0) * NormalizePageSize(pageSize);
}
