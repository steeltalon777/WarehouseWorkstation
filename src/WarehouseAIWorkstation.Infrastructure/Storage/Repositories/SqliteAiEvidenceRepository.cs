using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiEvidenceRepository.
/// </summary>
public sealed class SqliteAiEvidenceRepository : RepositoryBase, IAiEvidenceRepository
{
    public SqliteAiEvidenceRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiEvidence evidence, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiEvidence
              (Id, SessionId, SourceType, SourceReference, Title, Content, Reason, RecommendationId, RequestDraftId, CreatedAt)
              VALUES (@id, @sessionId, @sourceType, @sourceRef, @title, @content, @reason, @recId, @draftId, @createdAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", evidence.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", evidence.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@sourceType", evidence.SourceType);
                cmd.Parameters.AddWithValue("@sourceRef", evidence.SourceReference);
                cmd.Parameters.AddWithValue("@title", evidence.Title);
                cmd.Parameters.AddWithValue("@content", evidence.Content);
                cmd.Parameters.AddWithValue("@reason", evidence.Reason);
                cmd.Parameters.AddWithValue("@recId", (object?)evidence.RecommendationId?.ToString("N") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@draftId", (object?)evidence.RequestDraftId?.ToString("N") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@createdAt", evidence.CreatedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(evidence.Id);
    }

    public async Task<Result<AiEvidence?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var evidence = await QueryFirstOrDefaultAsync(
            "SELECT Id, SessionId, SourceType, SourceReference, Title, Content, Reason, RecommendationId, RequestDraftId, CreatedAt FROM AiEvidence WHERE Id = @id;",
            MapEvidence,
            ct,
            ("@id", id.ToString("N")));
        return Result<AiEvidence?>.Success(evidence);
    }

    public async Task<Result<IReadOnlyList<AiEvidence>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        var evidences = await QueryAsync(
            "SELECT Id, SessionId, SourceType, SourceReference, Title, Content, Reason, RecommendationId, RequestDraftId, CreatedAt FROM AiEvidence WHERE SessionId = @sessionId ORDER BY CreatedAt DESC;",
            MapEvidence,
            ct,
            ("@sessionId", sessionId.ToString("N")));
        return Result<IReadOnlyList<AiEvidence>>.Success(evidences);
    }

    public async Task<Result<IReadOnlyList<AiEvidence>>> GetByRecommendationIdAsync(Guid recommendationId, CancellationToken ct = default)
    {
        var evidences = await QueryAsync(
            "SELECT Id, SessionId, SourceType, SourceReference, Title, Content, Reason, RecommendationId, RequestDraftId, CreatedAt FROM AiEvidence WHERE RecommendationId = @recId ORDER BY CreatedAt DESC;",
            MapEvidence,
            ct,
            ("@recId", recommendationId.ToString("N")));
        return Result<IReadOnlyList<AiEvidence>>.Success(evidences);
    }

    public async Task<Result<bool>> UpdateAsync(AiEvidence evidence, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE AiEvidence
              SET SourceType = @sourceType, SourceReference = @sourceRef, Title = @title,
                  Content = @content, Reason = @reason, RecommendationId = @recId,
                  RequestDraftId = @draftId
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", evidence.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sourceType", evidence.SourceType);
                cmd.Parameters.AddWithValue("@sourceRef", evidence.SourceReference);
                cmd.Parameters.AddWithValue("@title", evidence.Title);
                cmd.Parameters.AddWithValue("@content", evidence.Content);
                cmd.Parameters.AddWithValue("@reason", evidence.Reason);
                cmd.Parameters.AddWithValue("@recId", (object?)evidence.RecommendationId?.ToString("N") ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@draftId", (object?)evidence.RequestDraftId?.ToString("N") ?? DBNull.Value);
            },
            ct);
        return Result<bool>.Success(affected > 0);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM AiEvidence WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id.ToString("N")),
            ct);
        return Result<bool>.Success(affected > 0);
    }

    private static AiEvidence MapEvidence(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new AiEvidence
        {
            Id = Guid.Parse(reader.GetString(0)),
            SessionId = Guid.Parse(reader.GetString(1)),
            SourceType = reader.GetString(2),
            SourceReference = reader.GetString(3),
            Title = reader.GetString(4),
            Content = reader.GetString(5),
            Reason = reader.GetString(6),
            RecommendationId = reader.IsDBNull(7) ? null : Guid.Parse(reader.GetString(7)),
            RequestDraftId = reader.IsDBNull(8) ? null : Guid.Parse(reader.GetString(8)),
            CreatedAt = DateTime.Parse(reader.GetString(9))
        };
    }
}
