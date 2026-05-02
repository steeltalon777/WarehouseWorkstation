using System.Text.Json;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiExecutionSessionRepository.
/// </summary>
public sealed class SqliteAiExecutionSessionRepository : RepositoryBase, IAiExecutionSessionRepository
{
    public SqliteAiExecutionSessionRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiExecutionSession session, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiExecutionSessions
              (Id, ChatSessionId, Mode, Status, MaxSteps, MaxToolCalls, MaxDurationSeconds, MaxTokens,
               StepsExecuted, ToolCallsExecuted, TokensUsed, StartedAt, CompletedAt, ErrorMessage,
               ExecutedBy, RecommendationIds, RequestDraftIds, CreatedAt, UpdatedAt)
              VALUES (@id, @chatSessionId, @mode, @status, @maxSteps, @maxToolCalls, @maxDuration, @maxTokens,
                      @stepsExecuted, @toolCallsExecuted, @tokensUsed, @startedAt, @completedAt, @errorMessage,
                      @executedBy, @recIds, @draftIds, @createdAt, @updatedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", session.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@chatSessionId", session.ChatSessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@mode", (int)session.Mode);
                cmd.Parameters.AddWithValue("@status", (int)session.Status);
                cmd.Parameters.AddWithValue("@maxSteps", session.MaxSteps);
                cmd.Parameters.AddWithValue("@maxToolCalls", session.MaxToolCalls);
                cmd.Parameters.AddWithValue("@maxDuration", session.MaxDurationSeconds);
                cmd.Parameters.AddWithValue("@maxTokens", session.MaxTokens);
                cmd.Parameters.AddWithValue("@stepsExecuted", session.StepsExecuted);
                cmd.Parameters.AddWithValue("@toolCallsExecuted", session.ToolCallsExecuted);
                cmd.Parameters.AddWithValue("@tokensUsed", session.TokensUsed);
                cmd.Parameters.AddWithValue("@startedAt", (object?)session.StartedAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@completedAt", (object?)session.CompletedAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@errorMessage", (object?)session.ErrorMessage ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@executedBy", (object?)session.ExecutedBy ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@recIds", JsonSerializer.Serialize(session.RecommendationIds));
                cmd.Parameters.AddWithValue("@draftIds", JsonSerializer.Serialize(session.RequestDraftIds));
                cmd.Parameters.AddWithValue("@createdAt", session.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", session.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(session.Id);
    }

    public async Task<Result<AiExecutionSession?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var session = await QueryFirstOrDefaultAsync(
            "SELECT Id, ChatSessionId, Mode, Status, MaxSteps, MaxToolCalls, MaxDurationSeconds, MaxTokens, StepsExecuted, ToolCallsExecuted, TokensUsed, StartedAt, CompletedAt, ErrorMessage, ExecutedBy, RecommendationIds, RequestDraftIds, CreatedAt, UpdatedAt FROM AiExecutionSessions WHERE Id = @id;",
            MapSession,
            ct,
            ("@id", id.ToString("N")));
        return Result<AiExecutionSession?>.Success(session);
    }

    public async Task<Result<IReadOnlyList<AiExecutionSession>>> GetByChatSessionIdAsync(Guid chatSessionId, CancellationToken ct = default)
    {
        var sessions = await QueryAsync(
            "SELECT Id, ChatSessionId, Mode, Status, MaxSteps, MaxToolCalls, MaxDurationSeconds, MaxTokens, StepsExecuted, ToolCallsExecuted, TokensUsed, StartedAt, CompletedAt, ErrorMessage, ExecutedBy, RecommendationIds, RequestDraftIds, CreatedAt, UpdatedAt FROM AiExecutionSessions WHERE ChatSessionId = @chatSessionId ORDER BY CreatedAt DESC;",
            MapSession,
            ct,
            ("@chatSessionId", chatSessionId.ToString("N")));
        return Result<IReadOnlyList<AiExecutionSession>>.Success(sessions);
    }

    public async Task<Result<IReadOnlyList<AiExecutionSession>>> GetByStatusAsync(AiExecutionStatus status, CancellationToken ct = default)
    {
        var sessions = await QueryAsync(
            "SELECT Id, ChatSessionId, Mode, Status, MaxSteps, MaxToolCalls, MaxDurationSeconds, MaxTokens, StepsExecuted, ToolCallsExecuted, TokensUsed, StartedAt, CompletedAt, ErrorMessage, ExecutedBy, RecommendationIds, RequestDraftIds, CreatedAt, UpdatedAt FROM AiExecutionSessions WHERE Status = @status ORDER BY CreatedAt DESC;",
            MapSession,
            ct,
            ("@status", (int)status));
        return Result<IReadOnlyList<AiExecutionSession>>.Success(sessions);
    }

    public async Task<Result<IReadOnlyList<AiExecutionSession>>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        var sessions = await QueryAsync(
            "SELECT Id, ChatSessionId, Mode, Status, MaxSteps, MaxToolCalls, MaxDurationSeconds, MaxTokens, StepsExecuted, ToolCallsExecuted, TokensUsed, StartedAt, CompletedAt, ErrorMessage, ExecutedBy, RecommendationIds, RequestDraftIds, CreatedAt, UpdatedAt FROM AiExecutionSessions ORDER BY CreatedAt DESC LIMIT @limit;",
            MapSession,
            ct,
            ("@limit", limit));
        return Result<IReadOnlyList<AiExecutionSession>>.Success(sessions);
    }

    public async Task<Result<bool>> UpdateAsync(AiExecutionSession session, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE AiExecutionSessions
              SET Status = @status, StepsExecuted = @stepsExecuted, ToolCallsExecuted = @toolCallsExecuted,
                  TokensUsed = @tokensUsed, StartedAt = @startedAt, CompletedAt = @completedAt,
                  ErrorMessage = @errorMessage, RecommendationIds = @recIds, RequestDraftIds = @draftIds,
                  UpdatedAt = @updatedAt
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", session.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@status", (int)session.Status);
                cmd.Parameters.AddWithValue("@stepsExecuted", session.StepsExecuted);
                cmd.Parameters.AddWithValue("@toolCallsExecuted", session.ToolCallsExecuted);
                cmd.Parameters.AddWithValue("@tokensUsed", session.TokensUsed);
                cmd.Parameters.AddWithValue("@startedAt", (object?)session.StartedAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@completedAt", (object?)session.CompletedAt?.ToString("O") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@errorMessage", (object?)session.ErrorMessage ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@recIds", JsonSerializer.Serialize(session.RecommendationIds));
                cmd.Parameters.AddWithValue("@draftIds", JsonSerializer.Serialize(session.RequestDraftIds));
                cmd.Parameters.AddWithValue("@updatedAt", session.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<bool>.Success(affected > 0);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM AiExecutionSessions WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id.ToString("N")),
            ct);
        return Result<bool>.Success(affected > 0);
    }

    private static AiExecutionSession MapSession(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        var recIdsJson = reader.IsDBNull(15) ? "[]" : reader.GetString(15);
        var draftIdsJson = reader.IsDBNull(16) ? "[]" : reader.GetString(16);

        return new AiExecutionSession
        {
            Id = Guid.Parse(reader.GetString(0)),
            ChatSessionId = Guid.Parse(reader.GetString(1)),
            Mode = (ChatMode)reader.GetInt32(2),
            Status = (AiExecutionStatus)reader.GetInt32(3),
            MaxSteps = reader.GetInt32(4),
            MaxToolCalls = reader.GetInt32(5),
            MaxDurationSeconds = reader.GetInt32(6),
            MaxTokens = reader.GetInt32(7),
            StepsExecuted = reader.GetInt32(8),
            ToolCallsExecuted = reader.GetInt32(9),
            TokensUsed = reader.GetInt32(10),
            StartedAt = reader.IsDBNull(11) ? null : DateTime.Parse(reader.GetString(11)),
            CompletedAt = reader.IsDBNull(12) ? null : DateTime.Parse(reader.GetString(12)),
            ErrorMessage = reader.IsDBNull(13) ? null : reader.GetString(13),
            ExecutedBy = reader.IsDBNull(14) ? null : reader.GetString(14),
            RecommendationIds = JsonSerializer.Deserialize<IReadOnlyList<Guid>>(recIdsJson) ?? Array.Empty<Guid>(),
            RequestDraftIds = JsonSerializer.Deserialize<IReadOnlyList<Guid>>(draftIdsJson) ?? Array.Empty<Guid>(),
            CreatedAt = DateTime.Parse(reader.GetString(17)),
            UpdatedAt = DateTime.Parse(reader.GetString(18))
        };
    }
}
