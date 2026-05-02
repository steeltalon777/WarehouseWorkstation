using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiExecutionBudgetSnapshotRepository.
/// </summary>
public sealed class SqliteAiExecutionBudgetSnapshotRepository : RepositoryBase, IAiExecutionBudgetSnapshotRepository
{
    public SqliteAiExecutionBudgetSnapshotRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiExecutionBudgetSnapshot snapshot, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiExecutionBudgetSnapshots
              (Id, ExecutionSessionId, StepsExecuted, ToolCallsExecuted, TokensUsed, ElapsedSeconds, CapturedAt)
              VALUES (@id, @executionSessionId, @steps, @toolCalls, @tokens, @elapsed, @capturedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", snapshot.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@executionSessionId", snapshot.ExecutionSessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@steps", snapshot.StepsExecuted);
                cmd.Parameters.AddWithValue("@toolCalls", snapshot.ToolCallsExecuted);
                cmd.Parameters.AddWithValue("@tokens", snapshot.TokensUsed);
                cmd.Parameters.AddWithValue("@elapsed", snapshot.ElapsedSeconds);
                cmd.Parameters.AddWithValue("@capturedAt", snapshot.CapturedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(snapshot.Id);
    }

    public async Task<Result<IReadOnlyList<AiExecutionBudgetSnapshot>>> GetByExecutionSessionIdAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var snapshots = await QueryAsync(
            "SELECT Id, ExecutionSessionId, StepsExecuted, ToolCallsExecuted, TokensUsed, ElapsedSeconds, CapturedAt FROM AiExecutionBudgetSnapshots WHERE ExecutionSessionId = @executionSessionId ORDER BY CapturedAt ASC;",
            MapSnapshot,
            ct,
            ("@executionSessionId", executionSessionId.ToString("N")));
        return Result<IReadOnlyList<AiExecutionBudgetSnapshot>>.Success(snapshots);
    }

    public async Task<Result<AiExecutionBudgetSnapshot?>> GetLatestAsync(Guid executionSessionId, CancellationToken ct = default)
    {
        var snapshot = await QueryFirstOrDefaultAsync(
            "SELECT Id, ExecutionSessionId, StepsExecuted, ToolCallsExecuted, TokensUsed, ElapsedSeconds, CapturedAt FROM AiExecutionBudgetSnapshots WHERE ExecutionSessionId = @executionSessionId ORDER BY CapturedAt DESC LIMIT 1;",
            MapSnapshot,
            ct,
            ("@executionSessionId", executionSessionId.ToString("N")));
        return Result<AiExecutionBudgetSnapshot?>.Success(snapshot);
    }

    private static AiExecutionBudgetSnapshot MapSnapshot(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new AiExecutionBudgetSnapshot
        {
            Id = Guid.Parse(reader.GetString(0)),
            ExecutionSessionId = Guid.Parse(reader.GetString(1)),
            StepsExecuted = reader.GetInt32(2),
            ToolCallsExecuted = reader.GetInt32(3),
            TokensUsed = reader.GetInt32(4),
            ElapsedSeconds = reader.GetDouble(5),
            CapturedAt = DateTime.Parse(reader.GetString(6))
        };
    }
}
