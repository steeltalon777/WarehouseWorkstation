using System.Diagnostics;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Models;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Domain.ToolResults;
using WarehouseAIWorkstation.Domain.Tools;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class ReadOnlyDirectoryToolService : IReadOnlyDirectoryToolService
{
    private readonly ISettingsService _settingsService;
    private readonly IAuthContextClient _authContextClient;
    private readonly ICatalogReadClient _catalogReadClient;
    private readonly IToolExecutionHistoryService _toolExecutionHistoryService;
    private readonly ILogger<ReadOnlyDirectoryToolService> _logger;

    public ReadOnlyDirectoryToolService(
        ISettingsService settingsService,
        IAuthContextClient authContextClient,
        ICatalogReadClient catalogReadClient,
        IToolExecutionHistoryService toolExecutionHistoryService,
        ILogger<ReadOnlyDirectoryToolService> logger)
    {
        _settingsService = settingsService;
        _authContextClient = authContextClient;
        _catalogReadClient = catalogReadClient;
        _toolExecutionHistoryService = toolExecutionHistoryService;
        _logger = logger;
    }

    public async Task<Result<ToolInvocationResult>> GetAuthContextAsync(CancellationToken ct = default)
    {
        const string endpoint = "/api/v1/auth/context";
        var stopwatch = Stopwatch.StartNew();
        var context = await WithSyncContextAsync((baseUrl, userToken) => _authContextClient.GetAuthContextAsync(baseUrl, userToken, ct));
        return await MapAsync(
            "get_auth_context",
            endpoint,
            stopwatch,
            context,
            data =>
            {
                var normalized = new NormalizedAuthContextResult
                {
                    Username = data.Username,
                    Role = data.Role,
                    IsRoot = data.IsRoot,
                    DefaultSiteName = data.DefaultSiteName,
                    AvailableSiteNames = data.AvailableSiteNames
                };

                var summary = $"Пользователь {normalized.Username}, роль {normalized.Role}, доступно {normalized.AvailableSiteNames.Count} площадок.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> SearchItemsAsync(string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default)
    {
        const string endpoint = "/api/v1/catalog/read/items";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetItemsAsync(baseUrl, userToken, search, categoryId, page, pageSize, siteId, ct));
        return await MapAsync(
            "search_items",
            endpoint,
            stopwatch,
            response,
            items =>
            {
                var normalized = items.Select(item => new NormalizedItemResult
                {
                    Id = item.Id,
                    Name = item.Name,
                    Sku = item.Sku,
                    CategoryName = item.CategoryName,
                    UnitName = item.UnitName,
                    IsActive = item.IsActive
                }).ToArray();

                var summary = $"Найдено {normalized.Length} позиций ТМЦ по запросу \"{search}\", страница {page}, page_size {pageSize}.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> SearchCategoriesAsync(string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default)
    {
        const string endpoint = "/api/v1/catalog/read/categories";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetCategoriesAsync(baseUrl, userToken, search, parentId, page, pageSize, siteId, ct));
        return await MapAsync(
            "search_categories",
            endpoint,
            stopwatch,
            response,
            categories =>
            {
                var normalized = categories.Select(category => new NormalizedCategoryResult
                {
                    Id = category.Id,
                    Name = category.Name,
                    ParentName = category.ParentName,
                    IsActive = category.IsActive
                }).ToArray();

                var summary = $"Найдено {normalized.Length} категорий по запросу \"{search}\".";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> GetCategoryItemsAsync(int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default)
    {
        var endpoint = $"/api/v1/catalog/read/categories/{categoryId}/items";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetCategoryItemsAsync(baseUrl, userToken, categoryId, search, page, pageSize, siteId, ct));
        return await MapAsync(
            "get_category_items",
            endpoint,
            stopwatch,
            response,
            items =>
            {
                var normalized = items.Select(item => new NormalizedItemResult
                {
                    Id = item.Id,
                    Name = item.Name,
                    Sku = item.Sku,
                    CategoryName = item.CategoryName,
                    UnitName = item.UnitName,
                    IsActive = item.IsActive
                }).ToArray();

                var summary = $"В категории {categoryId} найдено {normalized.Length} ТМЦ.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> GetCategoryChildrenAsync(int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default)
    {
        var endpoint = $"/api/v1/catalog/read/categories/{categoryId}/children";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetCategoryChildrenAsync(baseUrl, userToken, categoryId, page, pageSize, siteId, ct));
        return await MapAsync(
            "get_category_children",
            endpoint,
            stopwatch,
            response,
            categories =>
            {
                var normalized = categories.Select(category => new NormalizedCategoryResult
                {
                    Id = category.Id,
                    Name = category.Name,
                    ParentName = category.ParentName,
                    IsActive = category.IsActive
                }).ToArray();

                var summary = $"Для категории {categoryId} найдено {normalized.Length} дочерних категорий.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> GetCategoryParentChainAsync(int categoryId, int? siteId, CancellationToken ct = default)
    {
        var endpoint = $"/api/v1/catalog/read/categories/{categoryId}/parent-chain";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetCategoryParentChainAsync(baseUrl, userToken, categoryId, siteId, ct));
        return await MapAsync(
            "get_category_parent_chain",
            endpoint,
            stopwatch,
            response,
            categories =>
            {
                var normalized = categories.Select(category => new NormalizedCategoryResult
                {
                    Id = category.Id,
                    Name = category.Name,
                    ParentName = category.ParentName,
                    IsActive = category.IsActive
                }).ToArray();

                var summary = $"Цепочка родителей категории {categoryId} содержит {normalized.Length} узлов.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> ListUnitsAsync(string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default)
    {
        const string endpoint = "/api/v1/catalog/units";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetUnitsAsync(baseUrl, userToken, updatedAfter, limit, siteId, ct));
        return await MapAsync(
            "list_units",
            endpoint,
            stopwatch,
            response,
            units =>
            {
                var normalized = units.Select(unit => new NormalizedUnitResult
                {
                    Id = unit.Id,
                    Name = unit.Name,
                    Symbol = unit.Symbol,
                    IsActive = unit.IsActive
                }).ToArray();

                var summary = $"Получено {normalized.Length} единиц измерения.";
                return (summary, (object?)normalized);
            });
    }

    public async Task<Result<ToolInvocationResult>> ListSitesAsync(bool? isActive, CancellationToken ct = default)
    {
        const string endpoint = "/api/v1/catalog/sites";
        var stopwatch = Stopwatch.StartNew();
        var response = await WithSyncContextAsync((baseUrl, userToken) => _catalogReadClient.GetSitesAsync(baseUrl, userToken, isActive, ct));
        return await MapAsync(
            "list_sites",
            endpoint,
            stopwatch,
            response,
            sites =>
            {
                var normalized = sites.Select(site => new NormalizedSiteResult
                {
                    Id = site.Id,
                    Name = site.Name,
                    IsActive = site.IsActive
                }).ToArray();

                var summary = $"Получено {normalized.Length} площадок.";
                return (summary, (object?)normalized);
            });
    }

    private async Task<Result<T>> WithSyncContextAsync<T>(Func<string, string, Task<Result<T>>> action)
    {
        var settingsResult = await _settingsService.LoadAsync();
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            return Result<T>.Failure(settingsResult.Error ?? "Failed to load Sync settings.", settingsResult.ErrorCode);
        }

        var secretsResult = await _settingsService.LoadSecretsAsync();
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            return Result<T>.Failure(secretsResult.Error ?? "Failed to load Sync secrets.", secretsResult.ErrorCode);
        }

        var baseUrl = settingsResult.Value.SyncBaseUrl;
        var userToken = secretsResult.Value.AiSyncUserToken;
        return await action(baseUrl, userToken);
    }

    private async Task<Result<ToolInvocationResult>> MapAsync<T>(
        string toolName,
        string endpoint,
        Stopwatch stopwatch,
        Result<T> source,
        Func<T, (string Summary, object? Data)> mapper)
    {
        stopwatch.Stop();

        if (!source.IsSuccess || source.Value is null)
        {
            var status = source.ErrorCode == "sync_unauthorized"
                ? Domain.Tools.ToolInvocationStatus.Unauthorized
                : Domain.Tools.ToolInvocationStatus.Failed;
            var failedResult = new ToolInvocationResult
            {
                ToolName = toolName,
                Status = status,
                Summary = $"{toolName} failed.",
                ErrorMessage = source.Error,
                SourceEndpoint = endpoint,
                LatencyMs = stopwatch.ElapsedMilliseconds
            };
            await LogAsync(failedResult);
            return Result<ToolInvocationResult>.Failure(source.Error ?? $"{toolName} failed.", source.ErrorCode);
        }

        var mapped = mapper(source.Value);
        var result = new ToolInvocationResult
        {
            ToolName = toolName,
            Status = Domain.Tools.ToolInvocationStatus.Success,
            Summary = mapped.Summary,
            Data = mapped.Data,
            SourceEndpoint = endpoint,
            LatencyMs = stopwatch.ElapsedMilliseconds
        };

        await LogAsync(result);
        _logger.LogInformation(
            "Read-only directory tool completed. ToolName={ToolName}, Endpoint={Endpoint}, LatencyMs={LatencyMs}, Summary={Summary}",
            toolName,
            endpoint,
            result.LatencyMs,
            result.Summary);

        return Result<ToolInvocationResult>.Success(result);
    }

    private Task LogAsync(ToolInvocationResult result)
    {
        return _toolExecutionHistoryService.AddToolRunAsync(
            new ToolLogEntry(
                DateTimeOffset.Now,
                "directory-tools",
                result.ToolName,
                "sync-readonly",
                result.SourceEndpoint ?? string.Empty,
                result.Status.ToString(),
                (int)result.LatencyMs,
                result.Summary));
    }
}
