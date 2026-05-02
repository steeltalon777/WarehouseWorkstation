using System.Text.Json;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiRequestDraftRepository.
/// </summary>
public sealed class SqliteAiRequestDraftRepository : RepositoryBase, IAiRequestDraftRepository
{
    public SqliteAiRequestDraftRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiRequestDraft draft, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiRequestDrafts
              (Id, SessionId, Mode, Title, Summary, TargetDomain, ProposedPayload, Assumptions, Risks, EvidenceIds, RecommendationIds, Status, CreatedAt, UpdatedAt)
              VALUES (@id, @sessionId, @mode, @title, @summary, @targetDomain, @payload, @assumptions, @risks, @evidenceIds, @recIds, @status, @createdAt, @updatedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", draft.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", draft.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@mode", (int)draft.Mode);
                cmd.Parameters.AddWithValue("@title", draft.Title);
                cmd.Parameters.AddWithValue("@summary", draft.Summary);
                cmd.Parameters.AddWithValue("@targetDomain", draft.TargetDomain);
                cmd.Parameters.AddWithValue("@payload", draft.ProposedPayload);
                cmd.Parameters.AddWithValue("@assumptions", (object?)draft.Assumptions ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@risks", (object?)draft.Risks ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@evidenceIds", JsonSerializer.Serialize(draft.EvidenceIds));
                cmd.Parameters.AddWithValue("@recIds", JsonSerializer.Serialize(draft.RecommendationIds));
                cmd.Parameters.AddWithValue("@status", (int)draft.Status);
                cmd.Parameters.AddWithValue("@createdAt", draft.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", draft.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(draft.Id);
    }

    public async Task<Result<AiRequestDraft?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var draft = await QueryFirstOrDefaultAsync(
            "SELECT Id, SessionId, Mode, Title, Summary, TargetDomain, ProposedPayload, Assumptions, Risks, EvidenceIds, RecommendationIds, Status, CreatedAt, UpdatedAt FROM AiRequestDrafts WHERE Id = @id;",
            MapDraft,
            ct,
            ("@id", id.ToString("N")));
        return Result<AiRequestDraft?>.Success(draft);
    }

    public async Task<Result<IReadOnlyList<AiRequestDraft>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        var drafts = await QueryAsync(
            "SELECT Id, SessionId, Mode, Title, Summary, TargetDomain, ProposedPayload, Assumptions, Risks, EvidenceIds, RecommendationIds, Status, CreatedAt, UpdatedAt FROM AiRequestDrafts WHERE SessionId = @sessionId ORDER BY CreatedAt DESC;",
            MapDraft,
            ct,
            ("@sessionId", sessionId.ToString("N")));
        return Result<IReadOnlyList<AiRequestDraft>>.Success(drafts);
    }

    public async Task<Result<IReadOnlyList<AiRequestDraft>>> GetByStatusAsync(AiRequestDraftStatus status, CancellationToken ct = default)
    {
        var drafts = await QueryAsync(
            "SELECT Id, SessionId, Mode, Title, Summary, TargetDomain, ProposedPayload, Assumptions, Risks, EvidenceIds, RecommendationIds, Status, CreatedAt, UpdatedAt FROM AiRequestDrafts WHERE Status = @status ORDER BY CreatedAt DESC;",
            MapDraft,
            ct,
            ("@status", (int)status));
        return Result<IReadOnlyList<AiRequestDraft>>.Success(drafts);
    }

    public async Task<Result<bool>> UpdateAsync(AiRequestDraft draft, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE AiRequestDrafts
              SET Title = @title, Summary = @summary, TargetDomain = @targetDomain,
                  ProposedPayload = @payload, Assumptions = @assumptions, Risks = @risks,
                  EvidenceIds = @evidenceIds, RecommendationIds = @recIds, Status = @status,
                  UpdatedAt = @updatedAt
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", draft.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@title", draft.Title);
                cmd.Parameters.AddWithValue("@summary", draft.Summary);
                cmd.Parameters.AddWithValue("@targetDomain", draft.TargetDomain);
                cmd.Parameters.AddWithValue("@payload", draft.ProposedPayload);
                cmd.Parameters.AddWithValue("@assumptions", (object?)draft.Assumptions ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@risks", (object?)draft.Risks ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@evidenceIds", JsonSerializer.Serialize(draft.EvidenceIds));
                cmd.Parameters.AddWithValue("@recIds", JsonSerializer.Serialize(draft.RecommendationIds));
                cmd.Parameters.AddWithValue("@status", (int)draft.Status);
                cmd.Parameters.AddWithValue("@updatedAt", draft.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<bool>.Success(affected > 0);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM AiRequestDrafts WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id.ToString("N")),
            ct);
        return Result<bool>.Success(affected > 0);
    }

    private static AiRequestDraft MapDraft(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        var evidenceIdsJson = reader.IsDBNull(9) ? "[]" : reader.GetString(9);
        var recIdsJson = reader.IsDBNull(10) ? "[]" : reader.GetString(10);

        return new AiRequestDraft
        {
            Id = Guid.Parse(reader.GetString(0)),
            SessionId = Guid.Parse(reader.GetString(1)),
            Mode = (ChatMode)reader.GetInt32(2),
            Title = reader.GetString(3),
            Summary = reader.GetString(4),
            TargetDomain = reader.GetString(5),
            ProposedPayload = reader.GetString(6),
            Assumptions = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
            Risks = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
            EvidenceIds = JsonSerializer.Deserialize<IReadOnlyList<Guid>>(evidenceIdsJson) ?? Array.Empty<Guid>(),
            RecommendationIds = JsonSerializer.Deserialize<IReadOnlyList<Guid>>(recIdsJson) ?? Array.Empty<Guid>(),
            Status = (AiRequestDraftStatus)reader.GetInt32(11),
            CreatedAt = DateTime.Parse(reader.GetString(12)),
            UpdatedAt = DateTime.Parse(reader.GetString(13))
        };
    }
}
