using Microsoft.Extensions.Logging.Abstractions;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Services;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class ReadOnlyDirectoryToolServiceTests
{
    [Fact]
    public async Task SearchItemsAsync_ReturnsNormalizedSummary_AndWritesToolLog()
    {
        var history = new InMemoryToolExecutionHistoryService();
        var service = new ReadOnlyDirectoryToolService(
            new StubSettingsService(),
            new FakeAuthContextClient(),
            new FakeCatalogReadClient(),
            history,
            NullLogger<ReadOnlyDirectoryToolService>.Instance);

        var result = await service.SearchItemsAsync("болт", null, 1, 20, null);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Contains("Найдено 1", result.Value!.Summary);

        var logEntries = await history.GetToolRunsAsync();
        Assert.Contains(logEntries, entry => entry.ToolName == "search_items");
    }

    private sealed class StubSettingsService : ISettingsService
    {
        public Task<Result<AppSettings>> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Result<AppSettings>.Success(
                    new AppSettings
                    {
                        SyncBaseUrl = "https://sync.local"
                    }));
        }

        public Task<Result> SaveAsync(AppSettings settings, SecretSettings secrets, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Result<SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                Result<SecretSettings>.Success(
                    new SecretSettings
                    {
                        AiSyncUserToken = "user-token"
                    }));
        }
    }

    private sealed class FakeAuthContextClient : IAuthContextClient
    {
        public Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
        {
            return Task.FromResult(
                Result<AuthContextResponse>.Success(
                    new AuthContextResponse
                    {
                        Username = "ai_observer",
                        Role = "observer",
                        AvailableSiteNames = ["Main"]
                    }));
        }
    }

    private sealed class FakeCatalogReadClient : ICatalogReadClient
    {
        public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default)
        {
            IReadOnlyList<CatalogItemResponse> items =
            [
                new()
                {
                    Id = "1",
                    Name = "Болт М8",
                    Sku = "BOLT-M8",
                    CategoryName = "Метизы",
                    UnitName = "шт",
                    IsActive = true
                }
            ];

            return Task.FromResult(Result<IReadOnlyList<CatalogItemResponse>>.Success(items));
        }

        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));

        public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetCategoryItemsAsync(string baseUrl, string userToken, int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<CatalogItemResponse>>.Success(Array.Empty<CatalogItemResponse>()));

        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryChildrenAsync(string baseUrl, string userToken, int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));

        public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryParentChainAsync(string baseUrl, string userToken, int categoryId, int? siteId, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<CategoryResponse>>.Success(Array.Empty<CategoryResponse>()));

        public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<UnitResponse>>.Success(Array.Empty<UnitResponse>()));

        public Task<Result<IReadOnlyList<SiteResponse>>> GetSitesAsync(string baseUrl, string userToken, bool? isActive, CancellationToken ct = default) =>
            Task.FromResult(Result<IReadOnlyList<SiteResponse>>.Success(Array.Empty<SiteResponse>()));
    }
}
