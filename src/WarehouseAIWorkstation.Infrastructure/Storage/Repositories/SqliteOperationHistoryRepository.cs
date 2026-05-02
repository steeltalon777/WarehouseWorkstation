using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IOperationHistoryRepository.
/// </summary>
public sealed class SqliteOperationHistoryRepository : RepositoryBase, IOperationHistoryRepository
{
    public SqliteOperationHistoryRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<long> AddAsync(OperationHistoryEntry entry, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO OperationsHistory 
              (OperationId, OperationType, Description, Payload, ExecutedAt, ExecutedBy)
              VALUES (@opId, @opType, @desc, @payload, @executedAt, @executedBy);
              SELECT last_insert_rowid();",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@opId", entry.OperationId);
                cmd.Parameters.AddWithValue("@opType", entry.OperationType);
                cmd.Parameters.AddWithValue("@desc", (object?)entry.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@payload", (object?)entry.Payload ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@executedAt", entry.ExecutedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@executedBy", (object?)entry.ExecutedBy ?? DBNull.Value);
            },
            ct);

        var result = await QueryFirstOrDefaultAsync(
            "SELECT last_insert_rowid();",
            reader => reader.GetInt64(0),
            ct);
        return result;
    }

    public async Task<OperationHistoryEntry?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, OperationId, OperationType, Description, Payload, ExecutedAt, ExecutedBy FROM OperationsHistory WHERE Id = @id;",
            MapEntry,
            ct,
            ("@id", id));
    }

    public async Task<OperationHistoryEntry?> GetByOperationIdAsync(string operationId, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, OperationId, OperationType, Description, Payload, ExecutedAt, ExecutedBy FROM OperationsHistory WHERE OperationId = @opId;",
            MapEntry,
            ct,
            ("@opId", operationId));
    }

    public async Task<IReadOnlyList<OperationHistoryEntry>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, OperationId, OperationType, Description, Payload, ExecutedAt, ExecutedBy FROM OperationsHistory ORDER BY ExecutedAt DESC LIMIT @limit;",
            MapEntry,
            ct,
            ("@limit", limit));
    }

    public async Task<IReadOnlyList<OperationHistoryEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, OperationId, OperationType, Description, Payload, ExecutedAt, ExecutedBy FROM OperationsHistory WHERE ExecutedAt >= @from AND ExecutedAt <= @to ORDER BY ExecutedAt DESC;",
            MapEntry,
            ct,
            ("@from", from.ToString("O")),
            ("@to", to.ToString("O")));
    }

    public async Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        return await ExecuteWithParamsAsync(
            "DELETE FROM OperationsHistory WHERE ExecutedAt < @cutoff;",
            cmd => cmd.Parameters.AddWithValue("@cutoff", cutoff.ToString("O")),
            ct);
    }

    public async Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        var result = await QueryFirstOrDefaultAsync(
            "SELECT COUNT(*) FROM OperationsHistory;",
            reader => reader.GetInt32(0),
            ct);
        return result;
    }

    private static OperationHistoryEntry MapEntry(SqliteDataReader reader)
    {
        return new OperationHistoryEntry
        {
            Id = reader.GetInt64(0),
            OperationId = reader.GetString(1),
            OperationType = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            Payload = reader.IsDBNull(4) ? null : reader.GetString(4),
            ExecutedAt = DateTime.Parse(reader.GetString(5)),
            ExecutedBy = reader.IsDBNull(6) ? null : reader.GetString(6)
        };
    }
}
