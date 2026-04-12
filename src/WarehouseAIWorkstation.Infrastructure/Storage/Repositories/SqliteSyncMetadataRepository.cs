using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of ISyncMetadataRepository.
/// </summary>
public sealed class SqliteSyncMetadataRepository : RepositoryBase, ISyncMetadataRepository
{
    public SqliteSyncMetadataRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default)
    {
        var result = await QueryFirstOrDefaultAsync(
            "SELECT GlobalState FROM SyncMetadata LIMIT 1;",
            reader => reader.GetString(0),
            ct);

        if (string.IsNullOrEmpty(result))
            return GlobalSyncState.NotBootstrapped;

        return Enum.TryParse<GlobalSyncState>(result, true, out var state)
            ? state
            : GlobalSyncState.NotBootstrapped;
    }

    public async Task SetGlobalStateAsync(GlobalSyncState state, CancellationToken ct = default)
    {
        // Ensure at least one row exists
        var count = await QueryAsync(
            "SELECT COUNT(*) FROM SyncMetadata;",
            reader => reader.GetInt32(0),
            ct);

        if (count.FirstOrDefault() == 0)
        {
            // Insert a default row
            await ExecuteWithParamsAsync(
                "INSERT INTO SyncMetadata (GlobalState, DatasetKey, DatasetState) VALUES (@state, 'global', 'initialized');",
                cmd => cmd.Parameters.AddWithValue("@state", state.ToString()),
                ct);
        }
        else
        {
            await ExecuteWithParamsAsync(
                "UPDATE SyncMetadata SET GlobalState = @state;",
                cmd => cmd.Parameters.AddWithValue("@state", state.ToString()),
                ct);
        }
    }

    public async Task<DatasetSyncMetadata?> GetDatasetMetadataAsync(string datasetKey, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT DatasetKey, DatasetState, LastAttemptAt, LastSuccessAt, LastErrorAt, LastErrorMessage, ServerCursor, ServerWatermark, ServerLastSyncTime FROM SyncMetadata WHERE DatasetKey = @key;",
            MapDatasetMetadata,
            ct,
            ("@key", datasetKey));
    }

    public async Task SaveDatasetMetadataAsync(DatasetSyncMetadata metadata, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO SyncMetadata 
              (DatasetKey, DatasetState, LastAttemptAt, LastSuccessAt, LastErrorAt, LastErrorMessage, ServerCursor, ServerWatermark, ServerLastSyncTime)
              VALUES (@key, @state, @attemptAt, @successAt, @errorAt, @errorMsg, @cursor, @watermark, @serverTime);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@key", metadata.DatasetKey);
                cmd.Parameters.AddWithValue("@state", metadata.State.ToString());
                cmd.Parameters.AddWithValue("@attemptAt", (object?)metadata.LastAttemptAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@successAt", (object?)metadata.LastSuccessAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@errorAt", (object?)metadata.LastErrorAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@errorMsg", (object?)metadata.LastErrorMessage ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cursor", (object?)metadata.ServerCursor ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@watermark", (object?)metadata.ServerWatermark ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@serverTime", (object?)metadata.ServerLastSyncTime ?? DBNull.Value);
            },
            ct);
    }

    public async Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetMetadataAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT DatasetKey, DatasetState, LastAttemptAt, LastSuccessAt, LastErrorAt, LastErrorMessage, ServerCursor, ServerWatermark, ServerLastSyncTime FROM SyncMetadata;",
            MapDatasetMetadata,
            ct);
    }

    private static DatasetSyncMetadata MapDatasetMetadata(SqliteDataReader reader)
    {
        return new DatasetSyncMetadata
        {
            DatasetKey = reader.GetString(0),
            State = Enum.TryParse<DatasetSyncState>(reader.GetString(1), true, out var s) ? s : DatasetSyncState.NotSynced,
            LastAttemptAt = reader.IsDBNull(2) ? null : DateTimeOffset.Parse(reader.GetString(2)),
            LastSuccessAt = reader.IsDBNull(3) ? null : DateTimeOffset.Parse(reader.GetString(3)),
            LastErrorAt = reader.IsDBNull(4) ? null : DateTimeOffset.Parse(reader.GetString(4)),
            LastErrorMessage = reader.IsDBNull(5) ? null : reader.GetString(5),
            ServerCursor = reader.IsDBNull(6) ? null : reader.GetString(6),
            ServerWatermark = reader.IsDBNull(7) ? null : reader.GetString(7),
            ServerLastSyncTime = reader.IsDBNull(8) ? null : reader.GetString(8)
        };
    }
}
