using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for request drafts.
/// </summary>
public interface IRequestDraftRepository
{
    Task<bool> SaveAsync(RequestDraft draft, CancellationToken ct = default);
    Task<RequestDraft?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<RequestDraft>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<RequestDraft>> GetByOwnerAsync(string owner, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
}
