using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IBalanceRepository.
/// </summary>
public sealed class SqliteBalanceRepository : RepositoryBase, IBalanceRepository
{
    public SqliteBalanceRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<bool> UpsertAsync(Balance balance, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO Balances 
              (Id, ItemId, SiteId, Quantity, Unit, LastSyncedAt)
              VALUES (@id, @itemId, @siteId, @qty, @unit, @syncedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", balance.Id);
                cmd.Parameters.AddWithValue("@itemId", balance.ItemId);
                cmd.Parameters.AddWithValue("@siteId", balance.SiteId);
                cmd.Parameters.AddWithValue("@qty", balance.Quantity);
                cmd.Parameters.AddWithValue("@unit", (object?)balance.Unit ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@syncedAt", balance.LastSyncedAt.ToString("O"));
            },
            ct);
        return true;
    }

    public async Task<Balance?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, ItemId, SiteId, Quantity, Unit, LastSyncedAt FROM Balances WHERE Id = @id;",
            MapBalance,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<Balance>> GetAllAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemId, SiteId, Quantity, Unit, LastSyncedAt FROM Balances;",
            MapBalance,
            ct);
    }

    public async Task<IReadOnlyList<Balance>> GetByItemIdAsync(string itemId, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemId, SiteId, Quantity, Unit, LastSyncedAt FROM Balances WHERE ItemId = @itemId;",
            MapBalance,
            ct,
            ("@itemId", itemId));
    }

    public async Task<IReadOnlyList<Balance>> GetBySiteIdAsync(string siteId, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, ItemId, SiteId, Quantity, Unit, LastSyncedAt FROM Balances WHERE SiteId = @siteId;",
            MapBalance,
            ct,
            ("@siteId", siteId));
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM Balances WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    public async Task<int> PurgeAllAsync(CancellationToken ct = default)
    {
        return await ExecuteAsync("DELETE FROM Balances;", ct);
    }

    public async Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT MAX(LastSyncedAt) FROM Balances;",
            reader => reader.IsDBNull(0) ? (DateTime?)null : DateTime.Parse(reader.GetString(0)),
            ct);
    }

    public async Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default)
    {
        await Task.CompletedTask;
    }

    private static Balance MapBalance(SqliteDataReader reader)
    {
        return new Balance
        {
            Id = reader.GetString(0),
            ItemId = reader.GetString(1),
            SiteId = reader.GetString(2),
            Quantity = reader.GetDouble(3),
            Unit = reader.IsDBNull(4) ? null : reader.GetString(4),
            LastSyncedAt = DateTime.Parse(reader.GetString(5))
        };
    }
}
