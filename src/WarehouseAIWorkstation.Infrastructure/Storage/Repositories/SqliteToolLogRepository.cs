using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IToolLogRepository.
/// </summary>
public sealed class SqliteToolLogRepository : RepositoryBase, IToolLogRepository
{
    public SqliteToolLogRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<long> AddEntryAsync(ToolLogEntry entry, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO ToolLog (InvocationId, ToolName, Status, Summary, Data, ErrorMessage, SourceEndpoint, LatencyMs, ExecutedAt)
              VALUES (@invId, @toolName, @status, @summary, @data, @errorMsg, @endpoint, @latency, @executedAt);
              SELECT last_insert_rowid();",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@invId", entry.InvocationId);
                cmd.Parameters.AddWithValue("@toolName", entry.ToolName);
                cmd.Parameters.AddWithValue("@status", (int)entry.Status);
                cmd.Parameters.AddWithValue("@summary", entry.Summary);
                cmd.Parameters.AddWithValue("@data", (object?)entry.Data ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@errorMsg", (object?)entry.ErrorMessage ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@endpoint", (object?)entry.SourceEndpoint ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@latency", entry.LatencyMs);
                cmd.Parameters.AddWithValue("@executedAt", entry.ExecutedAt.ToString("O"));
            },
            ct);

        // Get last inserted id
        var result = await QueryFirstOrDefaultAsync(
            "SELECT last_insert_rowid();",
            reader => reader.GetInt64(0),
            ct);

        return result;
    }

    public async Task<ToolLogEntry?> GetEntryAsync(long id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, InvocationId, ToolName, Status, Summary, Data, ErrorMessage, SourceEndpoint, LatencyMs, ExecutedAt FROM ToolLog WHERE Id = @id;",
            MapEntry,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<ToolLogEntry>> GetRecentEntriesAsync(int limit, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, InvocationId, ToolName, Status, Summary, Data, ErrorMessage, SourceEndpoint, LatencyMs, ExecutedAt FROM ToolLog ORDER BY ExecutedAt DESC LIMIT @limit;",
            MapEntry,
            ct,
            ("@limit", limit));
    }

    public async Task<IReadOnlyList<ToolLogEntry>> GetEntriesByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, InvocationId, ToolName, Status, Summary, Data, ErrorMessage, SourceEndpoint, LatencyMs, ExecutedAt FROM ToolLog WHERE ExecutedAt >= @from AND ExecutedAt <= @to ORDER BY ExecutedAt DESC;",
            MapEntry,
            ct,
            ("@from", from.ToString("O")),
            ("@to", to.ToString("O")));
    }

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        var result = await QueryFirstOrDefaultAsync(
            "SELECT COUNT(*) FROM ToolLog;",
            reader => reader.GetInt32(0),
            ct);
        return result;
    }

    public async Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        return await ExecuteWithParamsAsync(
            "DELETE FROM ToolLog WHERE ExecutedAt < @cutoff;",
            cmd => cmd.Parameters.AddWithValue("@cutoff", cutoff.ToString("O")),
            ct);
    }

    private static ToolLogEntry MapEntry(SqliteDataReader reader)
    {
        return new ToolLogEntry
        {
            Id = reader.GetInt64(0),
            InvocationId = reader.GetString(1),
            ToolName = reader.GetString(2),
            Status = (Domain.Tools.ToolInvocationStatus)reader.GetInt32(3),
            Summary = reader.GetString(4),
            Data = reader.IsDBNull(5) ? null : reader.GetString(5),
            ErrorMessage = reader.IsDBNull(6) ? null : reader.GetString(6),
            SourceEndpoint = reader.IsDBNull(7) ? null : reader.GetString(7),
            LatencyMs = reader.GetInt64(8),
            ExecutedAt = DateTime.Parse(reader.GetString(9))
        };
    }
}
