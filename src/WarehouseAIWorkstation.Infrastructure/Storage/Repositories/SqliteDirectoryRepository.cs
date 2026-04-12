using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IDirectoryRepository.
/// </summary>
public sealed class SqliteDirectoryRepository : RepositoryBase, IDirectoryRepository
{
    public SqliteDirectoryRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<bool> UpsertAsync(DirectoryItem item, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO DirectoryItems 
              (Id, ItemType, ParentId, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted)
              VALUES (@id, @type, @parentId, @name, @code, @desc, @meta, @syncedAt, @isDeleted);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", item.Id);
                cmd.Parameters.AddWithValue("@type", item.ItemType);
                cmd.Parameters.AddWithValue("@parentId", (object?)item.ParentId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@name", item.Name);
                cmd.Parameters.AddWithValue("@code", (object?)item.Code ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@desc", (object?)item.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@meta", (object?)item.Metadata ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@syncedAt", item.LastSyncedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@isDeleted", item.IsDeleted ? 1 : 0);
            },
            ct);
        return true;
    }

    public async Task<DirectoryItem?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, ItemType, ParentId, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM DirectoryItems WHERE Id = @id;",
            MapItem,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<DirectoryItem>> GetAllAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemType, ParentId, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM DirectoryItems WHERE IsDeleted = 0;",
            MapItem,
            ct);
    }

    public async Task<IReadOnlyList<DirectoryItem>> GetByTypeAsync(string itemType, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemType, ParentId, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM DirectoryItems WHERE ItemType = @type AND IsDeleted = 0;",
            MapItem,
            ct,
            ("@type", itemType));
    }

    public async Task<IReadOnlyList<DirectoryItem>> GetByParentIdAsync(string parentId, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemType, ParentId, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM DirectoryItems WHERE ParentId = @parentId AND IsDeleted = 0;",
            MapItem,
            ct,
            ("@parentId", parentId));
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM DirectoryItems WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    public async Task<int> PurgeAllAsync(CancellationToken ct = default)
    {
        return await ExecuteAsync("DELETE FROM DirectoryItems;", ct);
    }

    public async Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT MAX(LastSyncedAt) FROM DirectoryItems;",
            reader => reader.IsDBNull(0) ? (DateTime?)null : DateTime.Parse(reader.GetString(0)),
            ct);
    }

    public async Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default)
    {
        // This is a logical operation — actual items set their own LastSyncedAt on upsert.
        // This method exists for interface compatibility.
        await Task.CompletedTask;
    }

    private static DirectoryItem MapItem(SqliteDataReader reader)
    {
        return new DirectoryItem
        {
            Id = reader.GetString(0),
            ItemType = reader.GetString(1),
            ParentId = reader.IsDBNull(2) ? null : reader.GetString(2),
            Name = reader.GetString(3),
            Code = reader.IsDBNull(4) ? null : reader.GetString(4),
            Description = reader.IsDBNull(5) ? null : reader.GetString(5),
            Metadata = reader.IsDBNull(6) ? null : reader.GetString(6),
            LastSyncedAt = DateTime.Parse(reader.GetString(7)),
            IsDeleted = reader.GetInt32(8) != 0
        };
    }
}
