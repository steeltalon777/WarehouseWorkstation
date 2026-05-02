using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiToolLogRepository.
/// </summary>
public sealed class SqliteAiToolLogRepository : RepositoryBase, IAiToolLogRepository
{
    public SqliteAiToolLogRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiToolLogEntry entry, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiToolLog
              (Id, SessionId, StepNumber, ToolName, ToolIntent, InputSummary, ResultSummary, StartTime, EndTime, Status, ErrorText, CreatedAt)
              VALUES (@id, @sessionId, @step, @toolName, @intent, @inputSummary, @resultSummary, @startTime, @endTime, @status, @errorText, @createdAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", entry.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", entry.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@step", entry.StepNumber);
                cmd.Parameters.AddWithValue("@toolName", entry.ToolName);
                cmd.Parameters.AddWithValue("@intent", entry.ToolIntent);
                cmd.Parameters.AddWithValue("@inputSummary", entry.InputSummary);
                cmd.Parameters.AddWithValue("@resultSummary", entry.ResultSummary);
                cmd.Parameters.AddWithValue("@startTime", entry.StartTime.ToString("O"));
                cmd.Parameters.AddWithValue("@endTime", (object?)entry.EndTime.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", entry.Status);
                cmd.Parameters.AddWithValue("@errorText", (object?)entry.ErrorText ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@createdAt", entry.CreatedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(entry.Id);
    }

    public async Task<Result<AiToolLogEntry?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entry = await QueryFirstOrDefaultAsync(
            "SELECT Id, SessionId, StepNumber, ToolName, ToolIntent, InputSummary, ResultSummary, StartTime, EndTime, Status, ErrorText, CreatedAt FROM AiToolLog WHERE Id = @id;",
            MapEntry,
            ct,
            ("@id", id.ToString("N")));
        return Result<AiToolLogEntry?>.Success(entry);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        var entries = await QueryAsync(
            "SELECT Id, SessionId, StepNumber, ToolName, ToolIntent, InputSummary, ResultSummary, StartTime, EndTime, Status, ErrorText, CreatedAt FROM AiToolLog WHERE SessionId = @sessionId ORDER BY StepNumber ASC;",
            MapEntry,
            ct,
            ("@sessionId", sessionId.ToString("N")));
        return Result<IReadOnlyList<AiToolLogEntry>>.Success(entries);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetRecentEntriesAsync(int limit, CancellationToken ct = default)
    {
        var entries = await QueryAsync(
            "SELECT Id, SessionId, StepNumber, ToolName, ToolIntent, InputSummary, ResultSummary, StartTime, EndTime, Status, ErrorText, CreatedAt FROM AiToolLog ORDER BY StartTime DESC LIMIT @limit;",
            MapEntry,
            ct,
            ("@limit", limit));
        return Result<IReadOnlyList<AiToolLogEntry>>.Success(entries);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var entries = await QueryAsync(
            "SELECT Id, SessionId, StepNumber, ToolName, ToolIntent, InputSummary, ResultSummary, StartTime, EndTime, Status, ErrorText, CreatedAt FROM AiToolLog WHERE StartTime >= @from AND StartTime <= @to ORDER BY StartTime ASC;",
            MapEntry,
            ct,
            ("@from", from.ToString("O")),
            ("@to", to.ToString("O")));
        return Result<IReadOnlyList<AiToolLogEntry>>.Success(entries);
    }

    public async Task<Result<int>> GetTotalCountAsync(CancellationToken ct = default)
    {
        var count = await QueryFirstOrDefaultAsync(
            "SELECT COUNT(*) FROM AiToolLog;",
            reader => reader.GetInt32(0),
            ct);
        return Result<int>.Success(count);
    }

    public async Task<Result<int>> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM AiToolLog WHERE StartTime < @cutoff;",
            cmd => cmd.Parameters.AddWithValue("@cutoff", cutoff.ToString("O")),
            ct);
        return Result<int>.Success(affected);
    }

    private static AiToolLogEntry MapEntry(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new AiToolLogEntry
        {
            Id = Guid.Parse(reader.GetString(0)),
            SessionId = Guid.Parse(reader.GetString(1)),
            StepNumber = reader.GetInt32(2),
            ToolName = reader.GetString(3),
            ToolIntent = reader.GetString(4),
            InputSummary = reader.GetString(5),
            ResultSummary = reader.GetString(6),
            StartTime = DateTime.Parse(reader.GetString(7)),
            EndTime = reader.IsDBNull(8) ? DateTime.MinValue : DateTime.Parse(reader.GetString(8)),
            Status = reader.GetString(9),
            ErrorText = reader.IsDBNull(10) ? null : reader.GetString(10),
            CreatedAt = DateTime.Parse(reader.GetString(11))
        };
    }
}
