using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Services;

public class OperationServiceTests
{
    private readonly InMemoryOperationHistoryRepositoryForOperationService _operationRepo;
    private readonly OperationService _service;

    public OperationServiceTests()
    {
        _operationRepo = new InMemoryOperationHistoryRepositoryForOperationService();
        _service = new OperationService(_operationRepo);
    }

    [Fact]
    public async Task CreateOperationAsync_CreatesAndReturnsId()
    {
        // Arrange
        var request = new OperationCreateRequest
        {
            OperationType = "move",
            Description = "Перемещение ТМЦ",
            ExecutedBy = "user1"
        };

        // Act
        var result = await _service.CreateOperationAsync(request);

        // Assert
        Assert.True(result > 0);
    }

    [Fact]
    public async Task CreateOperationAsync_SetsDefaultExecutedAt()
    {
        // Arrange
        var request = new OperationCreateRequest
        {
            OperationType = "write_off",
            Description = "Списание"
        };

        // Act
        await _service.CreateOperationAsync(request);
        var operations = await _service.GetRecentOperationsAsync(10);

        // Assert
        Assert.Single(operations);
        Assert.True(operations[0].ExecutedAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task GetRecentOperationsAsync_ReturnsLimitedResults()
    {
        // Arrange
        for (int i = 0; i < 5; i++)
        {
            await _service.CreateOperationAsync(new OperationCreateRequest
            {
                OperationType = "test",
                Description = $"Test {i}"
            });
        }

        // Act
        var result = await _service.GetRecentOperationsAsync(3);

        // Assert
        Assert.True(result.Count <= 3);
    }

    [Fact]
    public async Task GetOperationsByDateRangeAsync_ReturnsMatchingOperations()
    {
        // Arrange
        var from = DateTime.UtcNow.AddDays(-1);
        var to = DateTime.UtcNow.AddDays(1);

        await _service.CreateOperationAsync(new OperationCreateRequest
        {
            OperationType = "test",
            Description = "Within range",
            ExecutedAt = DateTime.UtcNow
        });

        // Act
        var result = await _service.GetOperationsByDateRangeAsync(from, to);

        // Assert
        Assert.NotEmpty(result);
        Assert.Contains(result, o => o.Description == "Within range");
    }
}

sealed class InMemoryOperationHistoryRepositoryForOperationService : IOperationHistoryRepository
{
    private readonly List<OperationHistoryEntry> _data = new();
    private long _nextId = 1;

    public Task<long> AddAsync(OperationHistoryEntry entry, CancellationToken ct = default)
    {
        entry.Id = _nextId++;
        _data.Add(entry);
        return Task.FromResult(entry.Id);
    }

    public Task<OperationHistoryEntry?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var entry = _data.FirstOrDefault(e => e.Id == id);
        return Task.FromResult(entry);
    }

    public Task<OperationHistoryEntry?> GetByOperationIdAsync(string operationId, CancellationToken ct = default)
    {
        var entry = _data.FirstOrDefault(e => e.OperationId == operationId);
        return Task.FromResult(entry);
    }

    public Task<IReadOnlyList<OperationHistoryEntry>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        var result = _data.OrderByDescending(e => e.Id).Take(limit).ToList();
        return Task.FromResult<IReadOnlyList<OperationHistoryEntry>>(result);
    }

    public Task<IReadOnlyList<OperationHistoryEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var result = _data.Where(e => e.ExecutedAt >= from && e.ExecutedAt <= to).ToList();
        return Task.FromResult<IReadOnlyList<OperationHistoryEntry>>(result);
    }

    public Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default)
    {
        var toRemove = _data.Where(e => e.ExecutedAt < cutoff).ToList();
        foreach (var entry in toRemove)
        {
            _data.Remove(entry);
        }
        return Task.FromResult(toRemove.Count);
    }

    public Task<int> GetTotalCountAsync(CancellationToken ct = default)
    {
        return Task.FromResult(_data.Count);
    }
}
