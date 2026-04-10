using WarehouseAIWorkstation.Domain.Models;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class InMemoryToolExecutionHistoryService : IToolExecutionHistoryService
{
    private readonly List<ToolLogEntry> _entries = [];
    private readonly SemaphoreSlim _sync = new(1, 1);

    public async Task<IReadOnlyList<ToolLogEntry>> GetToolRunsAsync(CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            return _entries.OrderByDescending(entry => entry.Timestamp).ToArray();
        }
        finally
        {
            _sync.Release();
        }
    }

    public async Task AddToolRunAsync(ToolLogEntry entry, CancellationToken cancellationToken = default)
    {
        await _sync.WaitAsync(cancellationToken);
        try
        {
            _entries.Add(entry);
        }
        finally
        {
            _sync.Release();
        }
    }
}
