using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of ISiteRepository.
/// </summary>
public sealed class SqliteSiteRepository : RepositoryBase, ISiteRepository
{
    public SqliteSiteRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<bool> UpsertAsync(Site site, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO Sites 
              (Id, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted)
              VALUES (@id, @name, @code, @desc, @meta, @syncedAt, @isDeleted);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", site.Id);
                cmd.Parameters.AddWithValue("@name", site.Name);
                cmd.Parameters.AddWithValue("@code", (object?)site.Code ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@desc", (object?)site.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@meta", (object?)site.Metadata ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@syncedAt", site.LastSyncedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@isDeleted", site.IsDeleted ? 1 : 0);
            },
            ct);
        return true;
    }

    public async Task<Site?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM Sites WHERE Id = @id;",
            MapSite,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<Site>> GetAllAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, Name, Code, Description, Metadata, LastSyncedAt, IsDeleted FROM Sites WHERE IsDeleted = 0;",
            MapSite,
            ct);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM Sites WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    public async Task<int> PurgeAllAsync(CancellationToken ct = default)
    {
        return await ExecuteAsync("DELETE FROM Sites;", ct);
    }

    public async Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT MAX(LastSyncedAt) FROM Sites;",
            reader => reader.IsDBNull(0) ? (DateTime?)null : DateTime.Parse(reader.GetString(0)),
            ct);
    }

    public async Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default)
    {
        await Task.CompletedTask;
    }

    private static Site MapSite(SqliteDataReader reader)
    {
        return new Site
        {
            Id = reader.GetString(0),
            Name = reader.GetString(1),
            Code = reader.IsDBNull(2) ? null : reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            Metadata = reader.IsDBNull(4) ? null : reader.GetString(4),
            LastSyncedAt = DateTime.Parse(reader.GetString(5)),
            IsDeleted = reader.GetInt32(6) != 0
        };
    }
}
