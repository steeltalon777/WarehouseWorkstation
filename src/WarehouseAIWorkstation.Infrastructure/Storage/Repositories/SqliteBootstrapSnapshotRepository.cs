using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IBootstrapSnapshotRepository.
/// </summary>
public sealed class SqliteBootstrapSnapshotRepository : RepositoryBase, IBootstrapSnapshotRepository
{
    public SqliteBootstrapSnapshotRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<BootstrapSyncSnapshot?> GetSnapshotAsync(CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT ServerTime, ProtocolVersion, DeviceContext, RootIdentitySummary, RawPayload, LastSyncTimestamp, LastSyncStatus FROM BootstrapSyncSnapshot WHERE Id = 1;",
            reader => new BootstrapSyncSnapshot
            {
                ServerTime = reader.GetString(0),
                ProtocolVersion = reader.GetString(1),
                DeviceContext = reader.GetString(2),
                RootIdentitySummary = reader.IsDBNull(3) ? null : reader.GetString(3),
                RawPayload = reader.IsDBNull(4) ? null : reader.GetString(4),
                LastSyncTimestamp = reader.IsDBNull(5) ? null : reader.GetString(5),
                LastSyncStatus = reader.IsDBNull(6) ? "never" : reader.GetString(6)
            },
            ct);
    }

    public async Task SaveSnapshotAsync(BootstrapSyncSnapshot snapshot, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO BootstrapSyncSnapshot 
              (Id, ServerTime, ProtocolVersion, DeviceContext, RootIdentitySummary, RawPayload, LastSyncTimestamp, LastSyncStatus)
              VALUES (1, @serverTime, @protocolVersion, @deviceContext, @rootIdentity, @rawPayload, @lastSyncTs, @lastSyncStatus);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@serverTime", snapshot.ServerTime);
                cmd.Parameters.AddWithValue("@protocolVersion", snapshot.ProtocolVersion);
                cmd.Parameters.AddWithValue("@deviceContext", snapshot.DeviceContext);
                cmd.Parameters.AddWithValue("@rootIdentity", (object?)snapshot.RootIdentitySummary ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rawPayload", (object?)snapshot.RawPayload ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@lastSyncTs", (object?)snapshot.LastSyncTimestamp ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@lastSyncStatus", snapshot.LastSyncStatus);
            },
            ct);
    }
}
