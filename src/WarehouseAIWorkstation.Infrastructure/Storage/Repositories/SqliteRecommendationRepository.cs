using Microsoft.Data.Sqlite;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Infrastructure.Storage;

namespace WarehouseAIWorkstation.Infrastructure.Storage.Repositories;

/// <summary>
/// SQLite implementation of IRecommendationRepository.
/// </summary>
public sealed class SqliteRecommendationRepository : RepositoryBase, IRecommendationRepository
{
    public SqliteRecommendationRepository(ISqliteDatabaseFactory dbFactory) : base(dbFactory) { }

    public Task<string> AddAsync(Recommendation recommendation, CancellationToken ct = default)
    {
        return UpsertAsync(recommendation, ct);
    }

    public async Task<string> UpsertAsync(Recommendation recommendation, CancellationToken ct = default)
    {
        await ExecuteWithParamsAsync(
            @"INSERT OR REPLACE INTO Recommendations (Id, Content, Status, Source, CreatedAt, ItemId, CategoryId, OperationContext)
              VALUES (@id, @content, @status, @source, @createdAt, @itemId, @categoryId, @opContext);",
            cmd =>
            {
                cmd.Parameters.AddWithValue("@id", recommendation.Id);
                cmd.Parameters.AddWithValue("@content", recommendation.Content);
                cmd.Parameters.AddWithValue("@status", (object?)recommendation.Status ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@source", (object?)recommendation.Source ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@createdAt", recommendation.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("@itemId", (object?)recommendation.ItemId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@categoryId", (object?)recommendation.CategoryId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@opContext", (object?)recommendation.OperationContext ?? DBNull.Value);
            },
            ct);
        return recommendation.Id;
    }

    public async Task<Recommendation?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await QueryFirstOrDefaultAsync(
            "SELECT Id, Content, Status, Source, CreatedAt, ItemId, CategoryId, OperationContext FROM Recommendations WHERE Id = @id;",
            MapRecommendation,
            ct,
            ("@id", id));
    }

    public async Task<IReadOnlyList<Recommendation>> GetAllAsync(CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, Content, Status, Source, CreatedAt, ItemId, CategoryId, OperationContext FROM Recommendations ORDER BY CreatedAt DESC;",
            MapRecommendation,
            ct);
    }

    public async Task<IReadOnlyList<Recommendation>> GetByItemIdAsync(string itemId, CancellationToken ct = default)
    {
        return await QueryAsync(
            "SELECT Id, Content, Status, Source, CreatedAt, ItemId, CategoryId, OperationContext FROM Recommendations WHERE ItemId = @itemId ORDER BY CreatedAt DESC;",
            MapRecommendation,
            ct,
            ("@itemId", itemId));
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var affected = await ExecuteWithParamsAsync(
            "DELETE FROM Recommendations WHERE Id = @id;",
            cmd => cmd.Parameters.AddWithValue("@id", id),
            ct);
        return affected > 0;
    }

    public async Task<int> PurgeAllAsync(CancellationToken ct = default)
    {
        return await ExecuteAsync("DELETE FROM Recommendations;", ct);
    }

    private static Recommendation MapRecommendation(SqliteDataReader reader)
    {
        return new Recommendation
        {
            Id = reader.GetString(0),
            Content = reader.GetString(1),
            Status = reader.IsDBNull(2) ? null : reader.GetString(2),
            Source = reader.IsDBNull(3) ? null : reader.GetString(3),
            CreatedAt = DateTime.Parse(reader.GetString(4)),
            ItemId = reader.IsDBNull(5) ? null : reader.GetString(5),
            CategoryId = reader.IsDBNull(6) ? null : reader.GetString(6),
            OperationContext = reader.IsDBNull(7) ? null : reader.GetString(7)
        };
    }
}
