using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Services;

public class BalanceServiceTests
{
    private readonly InMemoryBalanceRepositoryForBalanceService _balanceRepo;
    private readonly BalanceService _service;

    public BalanceServiceTests()
    {
        _balanceRepo = new InMemoryBalanceRepositoryForBalanceService();
        _service = new BalanceService(_balanceRepo, NullLogger<BalanceService>.Instance);
    }

    [Fact]
    public async Task GetAllBalancesAsync_ReturnsAllBalances()
    {
        // Arrange
        var balances = new List<Balance>
        {
            new() { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10, Unit = "шт" },
            new() { Id = "2", ItemId = "item2", SiteId = "site2", Quantity = 20, Unit = "кг" }
        };
        foreach (var b in balances)
        {
            await _balanceRepo.AddAsync(b);
        }

        // Act
        var result = await _service.GetAllBalancesAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, b => b.ItemId == "item1");
        Assert.Contains(result, b => b.ItemId == "item2");
    }

    [Fact]
    public async Task GetBalancesByItemAsync_ReturnsMatchingBalances()
    {
        // Arrange
        await _balanceRepo.AddAsync(new Balance { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10 });
        await _balanceRepo.AddAsync(new Balance { Id = "2", ItemId = "item2", SiteId = "site1", Quantity = 20 });

        // Act
        var result = await _service.GetBalancesByItemAsync("item1");

        // Assert
        Assert.Single(result);
        Assert.Equal("item1", result[0].ItemId);
    }

    [Fact]
    public async Task GetBalancesBySiteAsync_ReturnsMatchingBalances()
    {
        // Arrange
        await _balanceRepo.AddAsync(new Balance { Id = "1", ItemId = "item1", SiteId = "site1", Quantity = 10 });
        await _balanceRepo.AddAsync(new Balance { Id = "2", ItemId = "item2", SiteId = "site2", Quantity = 20 });

        // Act
        var result = await _service.GetBalancesBySiteAsync("site1");

        // Assert
        Assert.Single(result);
        Assert.Equal("site1", result[0].SiteId);
    }

    [Fact]
    public async Task RefreshBalancesFromSyncAsync_CompletesWithoutError()
    {
        // Act & Assert - stub should not throw
        await _service.RefreshBalancesFromSyncAsync();
    }
}

sealed class InMemoryBalanceRepositoryForBalanceService : IBalanceRepository
{
    private readonly Dictionary<string, Balance> _data = new();

    public async Task<bool> AddAsync(Balance balance)
    {
        _data[balance.Id] = balance;
        return await Task.FromResult(true);
    }

    public Task<bool> UpsertAsync(Balance balance, CancellationToken ct = default)
    {
        _data[balance.Id] = balance;
        return Task.FromResult(true);
    }

    public Task<Balance?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        _data.TryGetValue(id, out var balance);
        return Task.FromResult(balance);
    }

    public Task<IReadOnlyList<Balance>> GetAllAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<Balance>>(_data.Values.ToList());
    }

    public Task<IReadOnlyList<Balance>> GetByItemIdAsync(string itemId, CancellationToken ct = default)
    {
        var result = _data.Values.Where(b => b.ItemId == itemId).ToList();
        return Task.FromResult<IReadOnlyList<Balance>>(result);
    }

    public Task<IReadOnlyList<Balance>> GetBySiteIdAsync(string siteId, CancellationToken ct = default)
    {
        var result = _data.Values.Where(b => b.SiteId == siteId).ToList();
        return Task.FromResult<IReadOnlyList<Balance>>(result);
    }

    public Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        return Task.FromResult(_data.Remove(id));
    }

    public Task<int> PurgeAllAsync(CancellationToken ct = default)
    {
        var count = _data.Count;
        _data.Clear();
        return Task.FromResult(count);
    }

    public Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default)
    {
        return Task.FromResult<DateTime?>(null);
    }

    public Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
