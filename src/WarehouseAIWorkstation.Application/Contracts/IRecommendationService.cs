using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IRecommendationService
{
    Task<Result<RecommendationSet>> AnalyzeAsync(DirectoryRecommendationQuery query, CancellationToken ct = default);

    Task<Result<RecommendationItem>> SetStatusAsync(string recommendationId, RecommendationStatus status, CancellationToken ct = default);

    Task<Result<BatchProposal>> AddToBatchAsync(IReadOnlyList<string> recommendationIds, CancellationToken ct = default);

    Task<Result<IReadOnlyList<RecommendationItem>>> GetCurrentAsync(CancellationToken ct = default);
}
