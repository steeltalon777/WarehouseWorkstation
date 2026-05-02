using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Sync;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests.Sync;

public class RefreshOrchestratorTests
{
    private readonly InMemorySyncMetadataRepository _syncRepo;
    private readonly SyncStateService _syncStateService;
    private readonly RefreshOrchestrator _orchestrator;

    public RefreshOrchestratorTests()
    {
        _syncRepo = new InMemorySyncMetadataRepository();
        _syncStateService = new SyncStateService(_syncRepo, Serilog.Log.ForContext<SyncStateService>());

        _orchestrator = new RefreshOrchestrator(
            _syncStateService,
            new InMemoryDirectoryRepository(),
            new InMemorySiteRepository(),
            new InMemoryBalanceRepository(),
            new InMemoryToolLogRepository(),
            new InMemoryRecommendationRepository(),
            new InMemoryRequestDraftRepository(),
            new InMemoryOperationHistoryRepository(),
            new InMemoryAttachmentMetadataRepository(),
            new InMemoryChatSessionStore(),
            new StubDirectoryWorkspaceSyncService(),
            Serilog.Log.ForContext<RefreshOrchestrator>());
    }

    [Fact]
    public async Task RefreshAllAsync_ReturnsSuccess_WhenAllDatasetsSucceed()
    {
        await _syncStateService.InitializeDefaultDatasetsAsync();

        var result = await _orchestrator.RefreshAllAsync();

        Assert.Equal(RefreshResult.Success, result);
    }

    [Fact]
    public async Task RefreshAllAsync_UpdatesGlobalState()
    {
        await _syncStateService.InitializeDefaultDatasetsAsync();

        await _orchestrator.RefreshAllAsync();
        var globalState = await _syncStateService.GetGlobalStateAsync();

        Assert.Equal(GlobalSyncState.Ready, globalState);
    }

    [Fact]
    public async Task RefreshDatasetAsync_ReturnsSuccess_ForValidDataset()
    {
        await _syncStateService.InitializeDefaultDatasetsAsync();

        var result = await _orchestrator.RefreshDatasetAsync(DatasetKeys.Directories);

        Assert.Equal(RefreshResult.Success, result);
    }

    [Fact]
    public async Task RefreshDatasetAsync_ReturnsFailure_ForUnknownDataset()
    {
        await _syncStateService.InitializeDefaultDatasetsAsync();

        var result = await _orchestrator.RefreshDatasetAsync("unknown_dataset");

        Assert.Equal(RefreshResult.Failure, result);
    }

    [Fact]
    public async Task IsRefreshInProgressAsync_ReturnsFalse_WhenNoRefreshRunning()
    {
        var inProgress = await _orchestrator.IsRefreshInProgressAsync();
        Assert.False(inProgress);
    }
}

// In-memory stubs for dependencies
public sealed class InMemoryDirectoryRepository : IDirectoryRepository
{
    public Task<bool> UpsertAsync(DirectoryItem item, CancellationToken ct = default) => Task.FromResult(true);
    public Task<DirectoryItem?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<DirectoryItem?>(null);
    public Task<IReadOnlyList<DirectoryItem>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItem>>(new List<DirectoryItem>());
    public Task<IReadOnlyList<DirectoryItem>> GetByTypeAsync(string itemType, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItem>>(new List<DirectoryItem>());
    public Task<IReadOnlyList<DirectoryItem>> GetByParentIdAsync(string parentId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItem>>(new List<DirectoryItem>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
    public Task<int> PurgeAllAsync(CancellationToken ct = default) => Task.FromResult(0);
    public Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default) => Task.FromResult<DateTime?>(null);
    public Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class InMemorySiteRepository : ISiteRepository
{
    public Task<bool> UpsertAsync(Site site, CancellationToken ct = default) => Task.FromResult(true);
    public Task<Site?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<Site?>(null);
    public Task<IReadOnlyList<Site>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Site>>(new List<Site>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
    public Task<int> PurgeAllAsync(CancellationToken ct = default) => Task.FromResult(0);
    public Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default) => Task.FromResult<DateTime?>(null);
    public Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class InMemoryBalanceRepository : IBalanceRepository
{
    public Task<bool> UpsertAsync(Balance balance, CancellationToken ct = default) => Task.FromResult(true);
    public Task<Balance?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<Balance?>(null);
    public Task<IReadOnlyList<Balance>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Balance>>(new List<Balance>());
    public Task<IReadOnlyList<Balance>> GetByItemIdAsync(string itemId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Balance>>(new List<Balance>());
    public Task<IReadOnlyList<Balance>> GetBySiteIdAsync(string siteId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Balance>>(new List<Balance>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
    public Task<int> PurgeAllAsync(CancellationToken ct = default) => Task.FromResult(0);
    public Task<DateTime?> GetLastSyncTimeAsync(CancellationToken ct = default) => Task.FromResult<DateTime?>(null);
    public Task SetLastSyncTimeAsync(DateTime syncTime, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class InMemoryToolLogRepository : IToolLogRepository
{
    public Task<long> AddEntryAsync(ToolLogEntry entry, CancellationToken ct = default) => Task.FromResult(0L);
    public Task<ToolLogEntry?> GetEntryAsync(long id, CancellationToken ct = default) => Task.FromResult<ToolLogEntry?>(null);
    public Task<IReadOnlyList<ToolLogEntry>> GetRecentEntriesAsync(int limit, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ToolLogEntry>>(new List<ToolLogEntry>());
    public Task<IReadOnlyList<ToolLogEntry>> GetEntriesByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ToolLogEntry>>(new List<ToolLogEntry>());
    public Task<int> GetTotalCountAsync(CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default) => Task.FromResult(0);
}

public sealed class InMemoryRecommendationRepository : IRecommendationRepository
{
    public Task<string> AddAsync(Recommendation recommendation, CancellationToken ct = default) => Task.FromResult("");
    public Task<string> UpsertAsync(Recommendation recommendation, CancellationToken ct = default) => Task.FromResult(recommendation.Id);
    public Task<Recommendation?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<Recommendation?>(null);
    public Task<IReadOnlyList<Recommendation>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Recommendation>>(new List<Recommendation>());
    public Task<IReadOnlyList<Recommendation>> GetByItemIdAsync(string itemId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Recommendation>>(new List<Recommendation>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
    public Task<int> PurgeAllAsync(CancellationToken ct = default) => Task.FromResult(0);
}

public sealed class InMemoryRequestDraftRepository : IRequestDraftRepository
{
    public Task<bool> SaveAsync(RequestDraft draft, CancellationToken ct = default) => Task.FromResult(true);
    public Task<RequestDraft?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<RequestDraft?>(null);
    public Task<IReadOnlyList<RequestDraft>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RequestDraft>>(new List<RequestDraft>());
    public Task<IReadOnlyList<RequestDraft>> GetByOwnerAsync(string owner, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RequestDraft>>(new List<RequestDraft>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
}

public sealed class InMemoryOperationHistoryRepository : IOperationHistoryRepository
{
    public Task<long> AddAsync(OperationHistoryEntry entry, CancellationToken ct = default) => Task.FromResult(0L);
    public Task<OperationHistoryEntry?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<OperationHistoryEntry?>(null);
    public Task<OperationHistoryEntry?> GetByOperationIdAsync(string operationId, CancellationToken ct = default) => Task.FromResult<OperationHistoryEntry?>(null);
    public Task<IReadOnlyList<OperationHistoryEntry>> GetRecentAsync(int limit, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<OperationHistoryEntry>>(new List<OperationHistoryEntry>());
    public Task<IReadOnlyList<OperationHistoryEntry>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<OperationHistoryEntry>>(new List<OperationHistoryEntry>());
    public Task<int> PurgeEntriesOlderThanAsync(DateTime cutoff, CancellationToken ct = default) => Task.FromResult(0);
    public Task<int> GetTotalCountAsync(CancellationToken ct = default) => Task.FromResult(0);
}

public sealed class InMemoryAttachmentMetadataRepository : IAttachmentMetadataRepository
{
    public Task<bool> SaveAsync(AttachmentMetadata metadata, CancellationToken ct = default) => Task.FromResult(true);
    public Task<AttachmentMetadata?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult<AttachmentMetadata?>(null);
    public Task<IReadOnlyList<AttachmentMetadata>> GetBySessionIdAsync(string sessionId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AttachmentMetadata>>(new List<AttachmentMetadata>());
    public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(true);
    public Task<int> DeleteBySessionIdAsync(string sessionId, CancellationToken ct = default) => Task.FromResult(0);
}

public sealed class InMemoryChatSessionStore : IChatSessionStore
{
    public Task<Domain.Chat.ChatSession> CreateSessionAsync(Domain.Chat.ChatSession session, CancellationToken ct = default) => Task.FromResult(session);
    public Task<IReadOnlyList<Domain.Chat.ChatSession>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Domain.Chat.ChatSession>>(new List<Domain.Chat.ChatSession>());
    public Task<Domain.Chat.ChatSession?> GetByIdAsync(Guid sessionId, CancellationToken ct = default) => Task.FromResult<Domain.Chat.ChatSession?>(null);
    public Task<bool> UpdateAsync(Domain.Chat.ChatSession session, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> DeleteAsync(Guid sessionId, CancellationToken ct = default) => Task.FromResult(true);
    public Task AddMessageAsync(Domain.Chat.ChatMessage message, CancellationToken ct = default) => Task.CompletedTask;
    public Task<IReadOnlyList<Domain.Chat.ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Domain.Chat.ChatMessage>>(new List<Domain.Chat.ChatMessage>());
    public Task AddAttachmentAsync(Domain.Attachments.ChatAttachment attachment, CancellationToken ct = default) => Task.CompletedTask;
    public Task RemoveAttachmentAsync(Guid attachmentId, CancellationToken ct = default) => Task.CompletedTask;
    public Task<IReadOnlyList<Domain.Attachments.ChatAttachment>> GetAttachmentsAsync(Guid sessionId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Domain.Attachments.ChatAttachment>>(new List<Domain.Attachments.ChatAttachment>());
    public Task<bool> UpdateMessageAsync(Domain.Chat.ChatMessage message, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> HasDataAsync(CancellationToken ct = default) => Task.FromResult(false);
}

public sealed class StubDirectoryWorkspaceSyncService : IDirectoryWorkspaceSyncService
{
    public Task<Result> EnsureCacheReadyAsync(CancellationToken ct = default) => Task.FromResult(Result.Success());
    public Task<Result> RefreshAsync(CancellationToken ct = default) => Task.FromResult(Result.Success());
}
