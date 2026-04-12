using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for recommendations.
/// </summary>
public interface IRecommendationRepository
{
    Task<string> AddAsync(Recommendation recommendation, CancellationToken ct = default);
    Task<string> UpsertAsync(Recommendation recommendation, CancellationToken ct = default);
    Task<Recommendation?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<Recommendation>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Recommendation>> GetByItemIdAsync(string itemId, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int> PurgeAllAsync(CancellationToken ct = default);
}
