using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IBatchDirectoryService
{
    Task<Result<BatchProposal>> BuildPreviewAsync(BatchProposal proposal, CancellationToken ct = default);

    Task<Result<BatchProposal>> ApplyAsync(BatchProposal proposal, CancellationToken ct = default);
}
