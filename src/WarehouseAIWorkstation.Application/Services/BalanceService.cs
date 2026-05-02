using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class BalanceService
{
    private readonly IBalanceRepository _balanceRepository;
    private readonly ILogger<BalanceService> _logger;

    public BalanceService(
        IBalanceRepository balanceRepository,
        ILogger<BalanceService> logger)
    {
        _balanceRepository = balanceRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Balance>> GetAllBalancesAsync(CancellationToken ct = default)
    {
        return await _balanceRepository.GetAllAsync(ct);
    }

    public async Task<IReadOnlyList<Balance>> GetBalancesByItemAsync(string itemId, CancellationToken ct = default)
    {
        return await _balanceRepository.GetByItemIdAsync(itemId, ct);
    }

    public async Task<IReadOnlyList<Balance>> GetBalancesBySiteAsync(string siteId, CancellationToken ct = default)
    {
        return await _balanceRepository.GetBySiteIdAsync(siteId, ct);
    }

    public async Task RefreshBalancesFromSyncAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("RefreshBalancesFromSyncAsync: sync requested (stub — no SyncServer balance API available)");
        await Task.CompletedTask;
    }
}
