using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Migrations;

/// <summary>
/// Migration for Stage 6 — AI Workspace + Governance.
/// Creates tables for AI evidence, recommendations, request drafts, tool log,
/// execution sessions, budget snapshots, and diagnostics snapshots.
/// Target version: 2
/// </summary>
public sealed class AiWorkspaceSchemaMigration : IMigration
{
    private readonly ISqliteDatabaseFactory _dbFactory;

    public int TargetVersion => 2;
    public string Name => "AI Workspace Schema (Stage 6)";

    public AiWorkspaceSchemaMigration(ISqliteDatabaseFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task ApplyAsync(CancellationToken ct = default)
    {
        await using var connection = _dbFactory.CreateConnection();
        await using var transaction = connection.BeginTransaction();

        try
        {
            // AI Evidence
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiEvidence (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    SourceType TEXT NOT NULL,
                    SourceReference TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    Content TEXT NOT NULL,
                    Reason TEXT NOT NULL,
                    RecommendationId TEXT,
                    RequestDraftId TEXT,
                    CreatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiEvidence_SessionId ON AiEvidence(SessionId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiEvidence_RecommendationId ON AiEvidence(RecommendationId);
            ");

            // AI Recommendations
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiRecommendations (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    Mode INTEGER NOT NULL,
                    ProblemType TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    Summary TEXT NOT NULL,
                    Reason TEXT NOT NULL,
                    Confidence TEXT NOT NULL DEFAULT 'medium',
                    Status INTEGER NOT NULL DEFAULT 0,
                    EvidenceIds TEXT,
                    LinkedEntityIds TEXT,
                    SuggestedNextStep TEXT,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiRecommendations_SessionId ON AiRecommendations(SessionId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiRecommendations_Status ON AiRecommendations(Status);
            ");

            // AI Request Drafts
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiRequestDrafts (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    Mode INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    Summary TEXT NOT NULL,
                    TargetDomain TEXT NOT NULL,
                    ProposedPayload TEXT NOT NULL,
                    Assumptions TEXT,
                    Risks TEXT,
                    EvidenceIds TEXT,
                    RecommendationIds TEXT,
                    Status INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiRequestDrafts_SessionId ON AiRequestDrafts(SessionId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiRequestDrafts_Status ON AiRequestDrafts(Status);
            ");

            // AI Tool Log
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiToolLog (
                    Id TEXT PRIMARY KEY,
                    SessionId TEXT NOT NULL,
                    StepNumber INTEGER NOT NULL,
                    ToolName TEXT NOT NULL,
                    ToolIntent TEXT NOT NULL,
                    InputSummary TEXT NOT NULL,
                    ResultSummary TEXT NOT NULL,
                    StartTime TEXT NOT NULL,
                    EndTime TEXT,
                    Status TEXT NOT NULL,
                    ErrorText TEXT,
                    CreatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiToolLog_SessionId ON AiToolLog(SessionId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiToolLog_StartTime ON AiToolLog(StartTime);
            ");

            // AI Execution Sessions
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiExecutionSessions (
                    Id TEXT PRIMARY KEY,
                    ChatSessionId TEXT NOT NULL,
                    Mode INTEGER NOT NULL,
                    Status INTEGER NOT NULL DEFAULT 0,
                    MaxSteps INTEGER NOT NULL DEFAULT 10,
                    MaxToolCalls INTEGER NOT NULL DEFAULT 50,
                    MaxDurationSeconds INTEGER NOT NULL DEFAULT 300,
                    MaxTokens INTEGER NOT NULL DEFAULT 8000,
                    StepsExecuted INTEGER NOT NULL DEFAULT 0,
                    ToolCallsExecuted INTEGER NOT NULL DEFAULT 0,
                    TokensUsed INTEGER NOT NULL DEFAULT 0,
                    StartedAt TEXT,
                    CompletedAt TEXT,
                    ErrorMessage TEXT,
                    ExecutedBy TEXT,
                    RecommendationIds TEXT,
                    RequestDraftIds TEXT,
                    CreatedAt TEXT NOT NULL,
                    UpdatedAt TEXT NOT NULL
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiExecutionSessions_ChatSessionId ON AiExecutionSessions(ChatSessionId);
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiExecutionSessions_Status ON AiExecutionSessions(Status);
            ");

            // Add ExecutedBy column for existing databases (safe if already exists)
            try
            {
                await ExecuteAsync(connection, @"ALTER TABLE AiExecutionSessions ADD COLUMN ExecutedBy TEXT;");
            }
            catch (Microsoft.Data.Sqlite.SqliteException)
            {
                // Column already exists — ignore
            }

            // AI Execution Budget Snapshots
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiExecutionBudgetSnapshots (
                    Id TEXT PRIMARY KEY,
                    ExecutionSessionId TEXT NOT NULL,
                    StepsExecuted INTEGER NOT NULL,
                    ToolCallsExecuted INTEGER NOT NULL,
                    TokensUsed INTEGER NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    CapturedAt TEXT NOT NULL,
                    FOREIGN KEY (ExecutionSessionId) REFERENCES AiExecutionSessions(Id) ON DELETE CASCADE
                );
            ");

            await ExecuteAsync(connection, @"
                CREATE INDEX IF NOT EXISTS IX_AiExecutionBudgetSnapshots_ExecutionSessionId ON AiExecutionBudgetSnapshots(ExecutionSessionId);
            ");

            // AI Diagnostics Snapshots
            await ExecuteAsync(connection, @"
                CREATE TABLE IF NOT EXISTS AiDiagnosticsSnapshots (
                    Id TEXT PRIMARY KEY,
                    IsGloballyEnabled INTEGER NOT NULL DEFAULT 0,
                    ProviderName TEXT NOT NULL,
                    ModelName TEXT NOT NULL,
                    BudgetConfig TEXT NOT NULL,
                    LastSuccessfulRunAt TEXT,
                    LastErrorAt TEXT,
                    LastErrorMessage TEXT,
                    CancelledRunsCount INTEGER NOT NULL DEFAULT 0,
                    GuardBlockedCount INTEGER NOT NULL DEFAULT 0,
                    AttachmentErrorsCount INTEGER NOT NULL DEFAULT 0,
                    ToolExecutionErrorsCount INTEGER NOT NULL DEFAULT 0,
                    HealthState TEXT NOT NULL DEFAULT 'unknown',
                    CapturedAt TEXT NOT NULL
                );
            ");

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public Task RollbackAsync(CancellationToken ct = default)
    {
        throw new NotSupportedException("Rollback of AI Workspace schema is not supported. Drop tables manually if needed.");
    }

    private static async Task<int> ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteNonQueryAsync();
    }
}
