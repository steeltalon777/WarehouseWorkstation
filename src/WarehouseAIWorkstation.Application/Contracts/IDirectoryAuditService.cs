using WarehouseAIWorkstation.Domain.Audit;
using WarehouseAIWorkstation.Domain.AuditResults;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IDirectoryAuditService
{
    Task<Result<DirectoryAuditResult>> RunAuditAsync(DirectoryAuditRequest request, CancellationToken ct = default);
}
