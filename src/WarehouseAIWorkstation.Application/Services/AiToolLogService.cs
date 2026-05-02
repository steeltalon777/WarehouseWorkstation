using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// Implementation of IAiToolLogService.
/// Records and reads persistent tool log entries.
/// Stage 6 — FR-6.
/// </summary>
public sealed class AiToolLogService : IAiToolLogService
{
    private readonly IAiToolLogRepository _toolLogRepository;
    private readonly ILogger<AiToolLogService> _logger;

    public AiToolLogService(
        IAiToolLogRepository toolLogRepository,
        ILogger<AiToolLogService> logger)
    {
        _toolLogRepository = toolLogRepository;
        _logger = logger;
    }

    public async Task<Result<Guid>> RecordAsync(AiToolLogEntry entry, CancellationToken ct = default)
    {
        var result = await _toolLogRepository.AddAsync(entry, ct);
        if (!result.IsSuccess)
        {
            _logger.LogError(result.Error, "Failed to record tool log entry. SessionId={SessionId}, Tool={Tool}", entry.SessionId, entry.ToolName);
            return Result<Guid>.Failure(result.Error!, result.ErrorCode);
        }

        _logger.LogDebug(
            "Tool log entry recorded. Id={Id}, SessionId={SessionId}, Tool={Tool}, Step={Step}",
            entry.Id, entry.SessionId, entry.ToolName, entry.StepNumber);

        return result;
    }

    public async Task<Result<AiToolLogEntry?>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await _toolLogRepository.GetByIdAsync(id, ct);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetBySessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        return await _toolLogRepository.GetBySessionIdAsync(sessionId, ct);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        return await _toolLogRepository.GetRecentEntriesAsync(limit, ct);
    }

    public async Task<Result<IReadOnlyList<AiToolLogEntry>>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await _toolLogRepository.GetByDateRangeAsync(from, to, ct);
    }

    public async Task<Result<int>> GetTotalCountAsync(CancellationToken ct = default)
    {
        return await _toolLogRepository.GetTotalCountAsync(ct);
    }

    public async Task<Result<int>> PurgeOldEntriesAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var result = await _toolLogRepository.PurgeEntriesOlderThanAsync(cutoff, ct);
        if (result.IsSuccess)
        {
            _logger.LogInformation("Purged {Count} tool log entries older than {Cutoff}", result.Value, cutoff);
        }
        return result;
    }
}
