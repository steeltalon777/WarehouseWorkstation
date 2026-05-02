using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Contracts;

/// <summary>
/// Repository for persisted printed documents.
/// </summary>
public interface IPrintedDocumentRepository
{
    Task<Result<bool>> UpsertAsync(PrintedDocument document, CancellationToken ct = default);
    Task<Result<PrintedDocument?>> GetByIdAsync(string id, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintedDocument>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintedDocument>>> GetByOperationIdAsync(string operationId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintedDocument>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
    Task<Result<int>> PurgeOlderThanAsync(DateTime cutoff, CancellationToken ct = default);
}

/// <summary>
/// Repository for print snapshot metadata.
/// </summary>
public interface IPrintSnapshotRepository
{
    Task<Result<bool>> InsertAsync(PrintSnapshotMetadata snapshot, string documentId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetByDocumentIdAsync(string documentId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PrintSnapshotMetadata>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
