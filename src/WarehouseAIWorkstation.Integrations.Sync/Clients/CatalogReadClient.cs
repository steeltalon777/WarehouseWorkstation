using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public sealed class CatalogReadClient : ICatalogReadClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogReadClient> _logger;

    public CatalogReadClient(HttpClient httpClient, ILogger<CatalogReadClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, string search, int? categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/read/items", new Dictionary<string, object?>
            {
                ["search"] = search,
                ["category_id"] = categoryId,
                ["page"] = page,
                ["page_size"] = pageSize,
                ["site_id"] = siteId
            }),
            userToken,
            ParseItems,
            ct);

    public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, string search, int? parentId, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/read/categories", new Dictionary<string, object?>
            {
                ["search"] = search,
                ["parent_id"] = parentId,
                ["page"] = page,
                ["page_size"] = pageSize,
                ["site_id"] = siteId
            }),
            userToken,
            ParseCategories,
            ct);

    public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetCategoryItemsAsync(string baseUrl, string userToken, int categoryId, string? search, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/items", new Dictionary<string, object?>
            {
                ["search"] = search,
                ["page"] = page,
                ["page_size"] = pageSize,
                ["site_id"] = siteId
            }),
            userToken,
            ParseItems,
            ct);

    public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryChildrenAsync(string baseUrl, string userToken, int categoryId, int page, int pageSize, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/children", new Dictionary<string, object?>
            {
                ["page"] = page,
                ["page_size"] = pageSize,
                ["site_id"] = siteId
            }),
            userToken,
            ParseCategories,
            ct);

    public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoryParentChainAsync(string baseUrl, string userToken, int categoryId, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/parent-chain", new Dictionary<string, object?>
            {
                ["site_id"] = siteId
            }),
            userToken,
            ParseCategories,
            ct);

    public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/units", new Dictionary<string, object?>
            {
                ["updated_after"] = updatedAfter,
                ["limit"] = limit,
                ["site_id"] = siteId
            }),
            userToken,
            ParseUnits,
            ct);

    public Task<Result<IReadOnlyList<SiteResponse>>> GetSitesAsync(string baseUrl, string userToken, bool? isActive, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/sites", new Dictionary<string, object?>
            {
                ["is_active"] = isActive
            }),
            userToken,
            ParseSites,
            ct);

    private async Task<Result<IReadOnlyList<T>>> SendListRequestAsync<T>(
        string uri,
        string userToken,
        Func<string, IReadOnlyList<T>> parser,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userToken))
        {
            return Result<IReadOnlyList<T>>.Failure("AI Sync user token is not configured.", "sync_user_token_missing");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        CatalogJsonMapper.AddUserHeaders(request, userToken);

        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return Result<IReadOnlyList<T>>.Failure("Unauthorized while reading Sync catalog.", "sync_unauthorized");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result<IReadOnlyList<T>>.Failure($"Sync catalog returned {(int)response.StatusCode}.", "sync_catalog_http_error");
            }

            return Result<IReadOnlyList<T>>.Success(parser(body));
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "Catalog read request timed out. Uri={Uri}", uri);
            return Result<IReadOnlyList<T>>.Failure($"Timeout while calling catalog endpoint: {exception.Message}", "sync_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Catalog read request failed. Uri={Uri}", uri);
            return Result<IReadOnlyList<T>>.Failure($"Network error while calling catalog endpoint: {exception.Message}", "sync_network_error");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Catalog read response JSON invalid. Uri={Uri}", uri);
            return Result<IReadOnlyList<T>>.Failure($"Invalid catalog JSON: {exception.Message}", "sync_invalid_json");
        }
    }

    private static IReadOnlyList<CatalogItemResponse> ParseItems(string body) => CatalogJsonMapper.ParseItems(body);
    private static IReadOnlyList<CategoryResponse> ParseCategories(string body) => CatalogJsonMapper.ParseCategories(body);
    private static IReadOnlyList<UnitResponse> ParseUnits(string body) => CatalogJsonMapper.ParseUnits(body);
    private static IReadOnlyList<SiteResponse> ParseSites(string body) => CatalogJsonMapper.ParseSites(body);
}
