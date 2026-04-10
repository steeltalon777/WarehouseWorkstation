using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IDirectoryAuditHeuristics
{
    Task<Result<IReadOnlyList<DirectoryAuditFinding>>> AnalyzeAsync(DirectoryAuditDataBundle bundle, CancellationToken ct = default);
}
