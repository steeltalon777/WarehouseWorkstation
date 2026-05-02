using System.Text.Json;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Infrastructure.Storage;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IAiRecommendationRepository.
/// </summary>
public sealed class SqliteAiRecommendationRepository : RepositoryBase, IAiRecommendationRepository
{
    public SqliteAiRecommendationRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public async Task<Result<Guid>> AddAsync(AiRecommendation recommendation, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT INTO AiRecommendations
              (Id, SessionId, Mode, ProblemType, Title, Summary, Reason, Confidence, Status, EvidenceIds, LinkedEntityIds, SuggestedNextStep, CreatedAt, UpdatedAt)
              VALUES (@id, @sessionId, @mode, @problemType, @title, @summary, @reason, @confidence, @status, @evidenceIds, @entityIds, @nextStep, @createdAt, @updatedAt);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", recommendation.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@sessionId", recommendation.SessionId.ToString("N"));
                cmd.Parameters.AddWithValue("@mode", (int)recommendation.Mode);
                cmd.Parameters.AddWithValue("@problemType", recommendation.ProblemType);
                cmd.Parameters.AddWithValue("@title", recommendation.Title);
                cmd.Parameters.AddWithValue("@summary", recommendation.Summary);
                cmd.Parameters.AddWithValue("@reason", recommendation.Reason);
                cmd.Parameters.AddWithValue("@confidence", recommendation.Confidence);
                cmd.Parameters.AddWithValue("@status", (int)recommendation.Status);
                cmd.Parameters.AddWithValue("@evidenceIds", JsonSerializer.Serialize(recommendation.EvidenceIds));
                cmd.Parameters.AddWithValue("@entityIds", JsonSerializer.Serialize(recommendation.LinkedEntityIds));
                cmd.Parameters.AddWithValue("@nextStep", recommendation.SuggestedNextStep);
                cmd.Parameters.AddWithValue("@createdAt", recommendation.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@updatedAt", recommendation.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<Guid>.Success(recommendation.Id);
    }

    public async Task<Result<AiRecommendation?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var recommendation = await QueryFirstOrDefaultAsync(
            "SELECT Id, SessionId, Mode, ProblemType, Title, Summary, Reason, Confidence, Status, EvidenceIds, LinkedEntityIds, SuggestedNextStep, CreatedAt, UpdatedAt FROM AiRecommendations WHERE Id = @id;",
            MapRecommendation,
            ct,
            ("@id", id.ToString("N")));
        return Result<AiRecommendation?>.Success(recommendation);
    }

    public async Task<Result<IReadOnlyList<AiRecommendation>>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        var recommendations = await QueryAsync(
            "SELECT Id, SessionId, Mode, ProblemType, Title, Summary, Reason, Confidence, Status, EvidenceIds, LinkedEntityIds, SuggestedNextStep, CreatedAt, UpdatedAt FROM AiRecommendations WHERE SessionId = @sessionId ORDER BY CreatedAt DESC;",
            MapRecommendation,
            ct,
            ("@sessionId", sessionId.ToString("N")));
        return Result<IReadOnlyList<AiRecommendation>>.Success(recommendations);
    }

    public async Task<Result<IReadOnlyList<AiRecommendation>>> GetByStatusAsync(AiRecommendationStatus status, CancellationToken ct = default)
    {
        var recommendations = await QueryAsync(
            "SELECT Id, SessionId, Mode, ProblemType, Title, Summary, Reason, Confidence, Status, EvidenceIds, LinkedEntityIds, SuggestedNextStep, CreatedAt, UpdatedAt FROM AiRecommendations WHERE Status = @status ORDER BY CreatedAt DESC;",
            MapRecommendation,
            ct,
            ("@status", (int)status));
        return Result<IReadOnlyList<AiRecommendation>>.Success(recommendations);
    }

    public async Task<Result<bool>> UpdateAsync(AiRecommendation recommendation, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            @"UPDATE AiRecommendations
              SET ProblemType = @problemType, Title = @title, Summary = @summary,
                  Reason = @reason, Confidence = @confidence, Status = @status,
                  EvidenceIds = @evidenceIds, LinkedEntityIds = @entityIds,
                  SuggestedNextStep = @nextStep, UpdatedAt = @updatedAt
              WHERE Id = @id;",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", recommendation.Id.ToString("N"));
                cmd.Parameters.AddWithValue("@problemType", recommendation.ProblemType);
                cmd.Parameters.AddWithValue("@title", recommendation.Title);
                cmd.Parameters.AddWithValue("@summary", recommendation.Summary);
                cmd.Parameters.AddWithValue("@reason", recommendation.Reason);
                cmd.Parameters.AddWithValue("@confidence", recommendation.Confidence);
                cmd.Parameters.AddWithValue("@status", (int)recommendation.Status);
                cmd.Parameters.AddWithValue("@evidenceIds", JsonSerializer.Serialize(recommendation.EvidenceIds));
                cmd.Parameters.AddWithValue("@entityIds", JsonSerializer.Serialize(recommendation.LinkedEntityIds));
                cmd.Parameters.AddWithValue("@nextStep", recommendation.SuggestedNextStep);
                cmd.Parameters.AddWithValue("@updatedAt", recommendation.UpdatedAt.ToString("O"));
            },
            ct);
        return Result<bool>.Success(affected > 0);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM AiRecommendations WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id.ToString("N")),
            ct);
        return Result<bool>.Success(affected > 0);
    }

    private static AiRecommendation MapRecommendation(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        var evidenceIdsJson = reader.IsDBNull(9) ? "[]" : reader.GetString(9);
        var entityIdsJson = reader.IsDBNull(10) ? "[]" : reader.GetString(10);

        return new AiRecommendation
        {
            Id = Guid.Parse(reader.GetString(0)),
            SessionId = Guid.Parse(reader.GetString(1)),
            Mode = (ChatMode)reader.GetInt32(2),
            ProblemType = reader.GetString(3),
            Title = reader.GetString(4),
            Summary = reader.GetString(5),
            Reason = reader.GetString(6),
            Confidence = reader.GetString(7),
            Status = (AiRecommendationStatus)reader.GetInt32(8),
            EvidenceIds = JsonSerializer.Deserialize<IReadOnlyList<Guid>>(evidenceIdsJson) ?? Array.Empty<Guid>(),
            LinkedEntityIds = JsonSerializer.Deserialize<IReadOnlyList<string>>(entityIdsJson) ?? Array.Empty<string>(),
            SuggestedNextStep = reader.IsDBNull(11) ? string.Empty : reader.GetString(11),
            CreatedAt = DateTime.Parse(reader.GetString(12)),
            UpdatedAt = DateTime.Parse(reader.GetString(13))
        };
    }
}
