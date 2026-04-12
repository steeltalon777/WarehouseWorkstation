using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for attachment metadata.
/// </summary>
public interface IAttachmentMetadataRepository
{
    Task<bool> SaveAsync(AttachmentMetadata metadata, CancellationToken ct = default);
    Task<AttachmentMetadata?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<AttachmentMetadata>> GetBySessionIdAsync(string sessionId, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<int> DeleteBySessionIdAsync(string sessionId, CancellationToken ct = default);
}
