using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Contracts;
using WarehouseAIWorkstation.Domain.Directory;
using WarehouseAIWorkstation.Domain.Sync;
using DirectoryItemModel = WarehouseAIWorkstation.Domain.Directory.DirectoryItem;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class DirectoryWorkspaceServiceTests
{
    [Fact]
    public async Task GetItemsAsync_ReadsRowsFromPersistentCache()
    {
        var repo = new InMemoryDirectoryWorkspaceRepository();
        await repo.UpsertItemAsync(new DirectoryItemModel { Id = "item-1", Name = "Болт М8", Sku = "BOLT-M8", CategoryName = "Метизы", UnitName = "шт", IsActive = true }, DateTimeOffset.UtcNow);
        var service = CreateService(repo);

        var result = await service.GetItemsAsync("болт", null, null, true, 1, 50);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value!);
        Assert.Equal("Болт М8", result.Value![0].Name);
    }

    [Fact]
    public async Task BuildPreviewAsync_FlagsDeleteInactiveValidation()
    {
        var repo = new InMemoryDirectoryWorkspaceRepository();
        await repo.UpsertItemAsync(new DirectoryItemModel { Id = "item-1", Name = "Болт М8", IsActive = true }, DateTimeOffset.UtcNow);
        var service = CreateService(repo);

        var preview = await service.BuildPreviewAsync(new BatchProposal
        {
            EntityType = DirectoryEntityType.Item,
            PlannedAction = BatchActionType.DeleteInactive,
            SelectedEntityIds = ["item-1"]
        });

        Assert.True(preview.IsSuccess);
        Assert.NotNull(preview.Value);
        Assert.Contains(preview.Value!.ValidationIssues, issue => issue.Contains("Нельзя удалить активную позицию", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AnalyzeAsync_MapsHeuristicsToRecommendations()
    {
        var repo = new InMemoryDirectoryWorkspaceRepository();
        await repo.UpsertItemAsync(new DirectoryItemModel { Id = "item-1", Name = "Test", Sku = "1", UnitName = "шт", IsActive = true }, DateTimeOffset.UtcNow);
        var service = CreateService(repo);

        var result = await service.AnalyzeAsync(new DirectoryRecommendationQuery { UserGoal = "Проведи аудит справочника" });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.NotEmpty(result.Value!.Items);
    }

    private static DirectoryWorkspaceService CreateService(InMemoryDirectoryWorkspaceRepository repo)
    {
        return new DirectoryWorkspaceService(
            repo,
            new InMemoryRecommendationRepository(),
            new DirectoryAuditHeuristics(),
            new StubSettingsService(),
            new StubCurrentSessionService(),
            new StubLocalUserStore(),
            new StubAuthContextClient(),
            new StubCatalogAdminClient(),
            new StubCatalogReadClient(),
            new StubSyncStateService(),
            NullLogger<DirectoryWorkspaceService>.Instance);
    }

    private sealed class StubSettingsService : ISettingsService
    {
        public Task<Result<Domain.Settings.AppSettings>> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result<Domain.Settings.AppSettings>.Success(new Domain.Settings.AppSettings { SyncBaseUrl = "https://sync.local" }));

        public Task<Result> SaveAsync(Domain.Settings.AppSettings settings, Domain.Settings.SecretSettings secrets, CancellationToken cancellationToken = default) => Task.FromResult(Result.Success());
        public Task<Result<Domain.Settings.AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Result<Domain.Settings.AppSettings>.Success(new Domain.Settings.AppSettings()));
        public Task<Result<Domain.Settings.SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Result<Domain.Settings.SecretSettings>.Success(new Domain.Settings.SecretSettings()));
    }

    private sealed class StubCurrentSessionService : ICurrentSessionService
    {
        public LocalSession? CurrentSession => new() { LocalUserId = Guid.NewGuid(), Username = "root", IsRoot = true, Role = "root" };
        public event Action? SessionChanged { add { } remove { } }
        public void SetSession(LocalSession session) { }
        public void ClearSession() { }
        public void UpdateSessionFromAuthContext(string role, bool isRoot, string? defaultSite, IReadOnlyList<string>? availableSites, TokenStatus tokenStatus) { }
    }

    private sealed class StubLocalUserStore : ILocalUserStore
    {
        public Task<Result<IReadOnlyList<LocalUser>>> GetAllAsync(CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<LocalUser>>.Success(Array.Empty<LocalUser>()));
        public Task<Result<LocalUser?>> GetByIdAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(Result<LocalUser?>.Success(new LocalUser { LocalUserId = userId, Username = "root", DisplayName = "Root" }));
        public Task<Result<LocalUser?>> GetByUsernameAsync(string username, CancellationToken ct = default) => Task.FromResult(Result<LocalUser?>.Success(null));
        public Task<Result> SaveAsync(LocalUser user, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<Result> DeleteAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<Result<LocalUserBinding?>> GetBindingAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(Result<LocalUserBinding?>.Success(new LocalUserBinding { LocalUserId = userId, EncryptedSyncToken = "user-token" }));
        public Task<Result> SaveBindingAsync(LocalUserBinding binding, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<Result> DeleteBindingAsync(Guid userId, CancellationToken ct = default) => Task.FromResult(Result.Success());
        public Task<Result<int>> MigrateFromJsonAsync(IReadOnlyList<LocalUser> jsonUsers, IReadOnlyList<LocalUserBinding> jsonBindings, CancellationToken ct = default) => Task.FromResult(Result<int>.Success(0));
    }

    private sealed class StubAuthContextClient : IAuthContextClient
    {
        public Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default) =>
            Task.FromResult(Result<AuthContextResponse>.Success(new AuthContextResponse { Username = "root", Role = "root", IsRoot = true }));
    }

    private sealed class StubCatalogAdminClient : ICatalogAdminClient
    {
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CatalogItemResponse>>.Success(Array.Empty<CatalogItemResponse>()));
        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));
        public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<UnitResponse>>.Success(Array.Empty<UnitResponse>()));
        public Task<Result<CatalogItemResponse>> CreateItemAsync(string baseUrl, string userToken, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<CatalogItemResponse>> UpdateItemAsync(string baseUrl, string userToken, string itemId, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result> DeleteItemAsync(string baseUrl, string userToken, string itemId, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<CategoryResponse>> CreateCategoryAsync(string baseUrl, string userToken, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<CategoryResponse>> UpdateCategoryAsync(string baseUrl, string userToken, string categoryId, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result> DeleteCategoryAsync(string baseUrl, string userToken, string categoryId, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<UnitResponse>> CreateUnitAsync(string baseUrl, string userToken, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<UnitResponse>> UpdateUnitAsync(string baseUrl, string userToken, string unitId, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result> DeleteUnitAsync(string baseUrl, string userToken, string unitId, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        
        // New batch operations (stubs)
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchCreateItemsAsync(string baseUrl, string userToken, BatchItemCreateRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchUpdateItemsAsync(string baseUrl, string userToken, BatchItemUpdateRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<BatchOperationResult>> BatchDeactivateItemsAsync(string baseUrl, string userToken, BatchItemDeactivateRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<BatchOperationResult>> BatchDeleteInactiveItemsAsync(string baseUrl, string userToken, BatchItemDeleteInactiveRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<BatchPreviewResult>> PreviewItemsAsync(string baseUrl, string userToken, BatchPreviewRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Result<SyncDeltaResponse>> GetSyncDeltaAsync(string baseUrl, string userToken, SyncDeltaRequest request, string? siteId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class StubCatalogReadClient : ICatalogReadClient
    {
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CatalogItemResponse>>.Success(Array.Empty<CatalogItemResponse>()));
        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetCategoryItemsAsync(string baseUrl, string userToken, int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CatalogItemResponse>>.Success(Array.Empty<CatalogItemResponse>()));
        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryChildrenAsync(string baseUrl, string userToken, int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));
        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryParentChainAsync(string baseUrl, string userToken, int categoryId, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));
        public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<UnitResponse>>.Success(Array.Empty<UnitResponse>()));
        public Task<Result<IReadOnlyList<SiteResponse>>> GetSitesAsync(string baseUrl, string userToken, bool? isActive, CancellationToken ct = default) => Task.FromResult(Result<IReadOnlyList<SiteResponse>>.Success(Array.Empty<SiteResponse>()));
    }

    private sealed class StubSyncStateService : ISyncStateService
    {
        public Task<GlobalSyncState> GetGlobalStateAsync(CancellationToken ct = default) => Task.FromResult(GlobalSyncState.Ready);
        public Task<IReadOnlyList<DatasetSyncMetadata>> GetAllDatasetStatesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DatasetSyncMetadata>>(Array.Empty<DatasetSyncMetadata>());
        public Task<DatasetSyncMetadata?> GetDatasetStateAsync(string datasetKey, CancellationToken ct = default) => Task.FromResult<DatasetSyncMetadata?>(null);
        public Task SetDatasetStateAsync(string datasetKey, DatasetSyncState state, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordDatasetAttemptAsync(string datasetKey, bool success, string? errorMessage = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateDatasetWatermarkAsync(string datasetKey, string watermark, string? cursor = null, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecalculateGlobalStateAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task InitializeDefaultDatasetsAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryRecommendationRepository : IRecommendationRepository
    {
        private readonly Dictionary<string, Recommendation> _store = new(StringComparer.OrdinalIgnoreCase);
        public Task<string> AddAsync(Recommendation recommendation, CancellationToken ct = default) => UpsertAsync(recommendation, ct);
        public Task<string> UpsertAsync(Recommendation recommendation, CancellationToken ct = default) { _store[recommendation.Id] = recommendation; return Task.FromResult(recommendation.Id); }
        public Task<Recommendation?> GetByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(_store.TryGetValue(id, out var value) ? value : null);
        public Task<IReadOnlyList<Recommendation>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Recommendation>>(_store.Values.ToArray());
        public Task<IReadOnlyList<Recommendation>> GetByItemIdAsync(string itemId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Recommendation>>(_store.Values.Where(x => x.ItemId == itemId).ToArray());
        public Task<bool> DeleteAsync(string id, CancellationToken ct = default) => Task.FromResult(_store.Remove(id));
        public Task<int> PurgeAllAsync(CancellationToken ct = default) { var count = _store.Count; _store.Clear(); return Task.FromResult(count); }
    }

    private sealed class InMemoryDirectoryWorkspaceRepository : IDirectoryWorkspaceRepository
    {
        private readonly Dictionary<string, DirectoryItemModel> _items = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DirectoryCategory> _categories = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DirectoryUnit> _units = new(StringComparer.OrdinalIgnoreCase);

        public Task<int> GetItemCountAsync(CancellationToken ct = default) => Task.FromResult(_items.Count);
        public Task<int> GetCategoryCountAsync(CancellationToken ct = default) => Task.FromResult(_categories.Count);
        public Task<int> GetUnitCountAsync(CancellationToken ct = default) => Task.FromResult(_units.Count);
        public Task<IReadOnlyList<DirectoryItemModel>> SearchItemsAsync(string? searchName, string? searchSku, string? categoryId, bool? isActive, int page, int pageSize, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItemModel>>(_items.Values.Where(x => (string.IsNullOrWhiteSpace(searchName) || x.Name.Contains(searchName, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrWhiteSpace(searchSku) || (x.Sku ?? string.Empty).Contains(searchSku, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrWhiteSpace(categoryId) || string.Equals(x.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)) && (!isActive.HasValue || x.IsActive == isActive.Value)).ToArray());
        public Task<IReadOnlyList<DirectoryCategory>> SearchCategoriesAsync(string? search, string? parentId, bool? isActive, int page, int pageSize, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryCategory>>(_categories.Values.Where(x => (string.IsNullOrWhiteSpace(search) || x.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrWhiteSpace(parentId) || string.Equals(x.ParentId, parentId, StringComparison.OrdinalIgnoreCase)) && (!isActive.HasValue || x.IsActive == isActive.Value)).ToArray());
        public Task<IReadOnlyList<DirectoryUnit>> SearchUnitsAsync(string? searchName, string? searchSymbol, bool? isActive, int page, int pageSize, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryUnit>>(_units.Values.Where(x => (string.IsNullOrWhiteSpace(searchName) || x.Name.Contains(searchName, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrWhiteSpace(searchSymbol) || (x.Symbol ?? string.Empty).Contains(searchSymbol, StringComparison.OrdinalIgnoreCase)) && (!isActive.HasValue || x.IsActive == isActive.Value)).ToArray());
        public Task<IReadOnlyList<DirectoryItemModel>> GetAllItemsAsync(bool? isActive = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItemModel>>(_items.Values.Where(x => !isActive.HasValue || x.IsActive == isActive.Value).ToArray());
        public Task<IReadOnlyList<DirectoryCategory>> GetAllCategoriesAsync(bool? isActive = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryCategory>>(_categories.Values.Where(x => !isActive.HasValue || x.IsActive == isActive.Value).ToArray());
        public Task<IReadOnlyList<DirectoryUnit>> GetAllUnitsAsync(bool? isActive = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryUnit>>(_units.Values.Where(x => !isActive.HasValue || x.IsActive == isActive.Value).ToArray());
        public Task<DirectoryItemModel?> GetItemByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(_items.TryGetValue(id, out var value) ? value : null);
        public Task<DirectoryCategory?> GetCategoryByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(_categories.TryGetValue(id, out var value) ? value : null);
        public Task<DirectoryUnit?> GetUnitByIdAsync(string id, CancellationToken ct = default) => Task.FromResult(_units.TryGetValue(id, out var value) ? value : null);
        public Task ReplaceSnapshotAsync(IReadOnlyList<DirectoryItemModel> items, IReadOnlyList<DirectoryCategory> categories, IReadOnlyList<DirectoryUnit> units, DateTimeOffset syncedAt, CancellationToken ct = default) { _items.Clear(); _categories.Clear(); _units.Clear(); foreach (var item in items) _items[item.Id] = item; foreach (var category in categories) _categories[category.Id] = category; foreach (var unit in units) _units[unit.Id] = unit; return Task.CompletedTask; }
        public Task UpsertItemAsync(DirectoryItemModel item, DateTimeOffset syncedAt, CancellationToken ct = default) { _items[item.Id] = item; return Task.CompletedTask; }
        public Task UpsertCategoryAsync(DirectoryCategory category, DateTimeOffset syncedAt, CancellationToken ct = default) { _categories[category.Id] = category; return Task.CompletedTask; }
        public Task UpsertUnitAsync(DirectoryUnit unit, DateTimeOffset syncedAt, CancellationToken ct = default) { _units[unit.Id] = unit; return Task.CompletedTask; }
        public Task DeleteItemAsync(string id, CancellationToken ct = default) { _items.Remove(id); return Task.CompletedTask; }
        public Task DeleteCategoryAsync(string id, CancellationToken ct = default) { _categories.Remove(id); return Task.CompletedTask; }
        public Task DeleteUnitAsync(string id, CancellationToken ct = default) { _units.Remove(id); return Task.CompletedTask; }
        public Task<IReadOnlyList<DirectoryItemModel>> GetInactiveItemsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryItemModel>>(_items.Values.Where(x => !x.IsActive && (ids is null || ids.Count == 0 || ids.Contains(x.Id, StringComparer.OrdinalIgnoreCase))).ToArray());
        public Task<IReadOnlyList<DirectoryCategory>> GetInactiveCategoriesAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryCategory>>(_categories.Values.Where(x => !x.IsActive && (ids is null || ids.Count == 0 || ids.Contains(x.Id, StringComparer.OrdinalIgnoreCase))).ToArray());
        public Task<IReadOnlyList<DirectoryUnit>> GetInactiveUnitsAsync(IReadOnlyList<string>? ids = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DirectoryUnit>>(_units.Values.Where(x => !x.IsActive && (ids is null || ids.Count == 0 || ids.Contains(x.Id, StringComparer.OrdinalIgnoreCase))).ToArray());
    }
}

