using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiDiagnosticsSnapshotRepository.
/// </summary>
public sealed class SqliteAiDiagnosticsSnapshotRepository : RepositoryBase, IAiDiagnosticsSnapshotRepository
{
    public SqliteAiDiagnosticsSnapshotRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiDiagnosticsSnapshot snapshot, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiDiagnosticsSnapshots
              (Id, IsGloballyEnabled, ProviderName, ModelName, BudgetConfig, LastSuccessfulRunAt, LastErrorAt, LastErrorMessage,
               CancelledRunsCount, GuardBlockedCount, AttachmentErrorsCount, ToolExecutionErrorsCount, HealthState, CapturedAt)
              VALUES (@id, @isEnabled, @provider, @model, @budget, @lastSuccess, @lastError, @lastErrorMsg,
                      @cancelledRuns, @guardBlocked, @attachmentErrors, @toolErrors, @health, @capturedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", snapshot.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@isEnabled", snapshot.IsGloballyEnabled ? 1 : 0);
                cmd.Parameters.AddWithValue("@provider", snapshot.ProviderName);
                cmd.Parameters.AddWithValue("@model", snapshot.ModelName);
                cmd.Parameters.AddWithValue("@budget", snapshot.BudgetConfig);
                cmd.Parameters.AddWithValue("@lastSuccess", (object?)snapshot.LastSuccessfulRunAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@lastError", (object?)snapshot.LastErrorAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@lastErrorMsg", (object?)snapshot.LastErrorMessage ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@cancelledRuns", snapshot.CancelledRunsCount);
                cmd.Parameters.AddWithValue("@guardBlocked", snapshot.GuardBlockedCount);
                cmd.Parameters.AddWithValue("@attachmentErrors", snapshot.AttachmentErrorsCount);
                cmd.Parameters.AddWithValue("@toolErrors", snapshot.ToolExecutionErrorsCount);
                cmd.Parameters.AddWithValue("@health", snapshot.HealthState);
                cmd.Parameters.AddWithValue("@capturedAt", snapshot.CapturedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(snapshot.Id);
    }

    public async Task<Result<AiDiagnosticsSnapshot?>> GetLatestAsync(CancellationToken ct = default)
    {
        var snapshot = await QueryFirstOrDefaultAsync(
            "SELECT Id, IsGloballyEnabled, ProviderName, ModelName, BudgetConfig, LastSuccessfulRunAt, LastErrorAt, LastErrorMessage, CancelledRunsCount, GuardBlockedCount, AttachmentErrorsCount, ToolExecutionErrorsCount, HealthState, CapturedAt FROM AiDiagnosticsSnapshots ORDER BY CapturedAt DESC LIMIT 1;",
            MapSnapshot,
            ct);
        return Result<AiDiagnosticsSnapshot?>.Success(snapshot);
    }

    public async Task<Result<IReadOnlyList<AiDiagnosticsSnapshot>>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        var snapshots = await QueryAsync(
            "SELECT Id, IsGloballyEnabled, ProviderName, ModelName, BudgetConfig, LastSuccessfulRunAt, LastErrorAt, LastErrorMessage, CancelledRunsCount, GuardBlockedCount, AttachmentErrorsCount, ToolExecutionErrorsCount, HealthState, CapturedAt FROM AiDiagnosticsSnapshots ORDER BY CapturedAt DESC LIMIT @limit;",
            MapSnapshot,
            ct,
            ("@limit", limit));
        return Result<IReadOnlyList<AiDiagnosticsSnapshot>>.Success(snapshots);
    }

    private static AiDiagnosticsSnapshot MapSnapshot(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new AiDiagnosticsSnapshot
        {
            Id = Guid.Parse(reader.GetString(0)),
            IsGloballyEnabled = reader.GetInt32(1) != 0,
            ProviderName = reader.GetString(2),
            ModelName = reader.GetString(3),
            BudgetConfig = reader.GetString(4),
            LastSuccessfulRunAt = reader.IsDBNull(5) ? null : DateTime.Parse(reader.GetString(5)),
            LastErrorAt = reader.IsDBNull(6) ? null : DateTime.Parse(reader.GetString(6)),
            LastErrorMessage = reader.IsDBNull(7) ? null : reader.GetString(7),
            CancelledRunsCount = reader.GetInt32(8),
            GuardBlockedCount = reader.GetInt32(9),
            AttachmentErrorsCount = reader.GetInt32(10),
            ToolExecutionErrorsCount = reader.GetInt32(11),
            HealthState = reader.GetString(12),
            CapturedAt = DateTime.Parse(reader.GetString(13))
        };
    }
}
