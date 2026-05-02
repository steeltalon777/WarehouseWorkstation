using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class OperationService
{
    private readonly IOperationHistoryRepository _operationHistoryRepository;

    public OperationService(IOperationHistoryRepository operationHistoryRepository)
    {
        _operationHistoryRepository = operationHistoryRepository;
    }

    public async Task<long> CreateOperationAsync(OperationCreateRequest request, CancellationToken ct = default)
    {
        var entry = new OperationHistoryEntry
        {
            OperationId = Guid.NewGuid().ToString("N"),
            OperationType = request.OperationType,
            Description = request.Description,
            Payload = request.Payload,
            ExecutedAt = request.ExecutedAt ?? DateTime.UtcNow,
            ExecutedBy = request.ExecutedBy
        };

        return await _operationHistoryRepository.AddAsync(entry, ct);
    }

    public async Task<IReadOnlyList<OperationHistoryEntry>> GetRecentOperationsAsync(int limit, CancellationToken ct = default)
    {
        return await _operationHistoryRepository.GetRecentAsync(limit, ct);
    }

    public async Task<IReadOnlyList<OperationHistoryEntry>> GetOperationsByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await _operationHistoryRepository.GetByDateRangeAsync(from, to, ct);
    }
}

public sealed record OperationCreateRequest
{
    public string OperationType { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Payload { get; init; }
    public DateTime? ExecutedAt { get; init; }
    public string? ExecutedBy { get; init; }
}
