using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public sealed class CatalogAdminClient : ICatalogAdminClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogAdminClient> _logger;

    public CatalogAdminClient(HttpClient httpClient, ILogger<CatalogAdminClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public Task<Result<IReadOnlyList<CatalogItemResponse>>> GetItemsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/items", new Dictionary<string, object?>
            {
                ["include_inactive"] = includeInactive,
                ["include_deleted"] = includeDeleted,
                ["page"] = page,
                ["page_size"] = pageSize
            }),
            userToken,
            siteId,
            CatalogJsonMapper.ParseItems,
            ct);

    public Task<Result<IReadOnlyList<CategoryResponse>>> GetCategoriesAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/categories", new Dictionary<string, object?>
            {
                ["include_inactive"] = includeInactive,
                ["include_deleted"] = includeDeleted,
                ["page"] = page,
                ["page_size"] = pageSize
            }),
            userToken,
            siteId,
            CatalogJsonMapper.ParseCategories,
            ct);

    public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, bool includeInactive, bool includeDeleted, int page, int pageSize, string? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/units", new Dictionary<string, object?>
            {
                ["include_inactive"] = includeInactive,
                ["include_deleted"] = includeDeleted,
                ["page"] = page,
                ["page_size"] = pageSize
            }),
            userToken,
            siteId,
            CatalogJsonMapper.ParseUnits,
            ct);

    public Task<Result<CatalogItemResponse>> CreateItemAsync(string baseUrl, string userToken, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(HttpMethod.Post, CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/items"), userToken, request, siteId, CatalogJsonMapper.ParseSingleItem, ct);

    public Task<Result<CatalogItemResponse>> UpdateItemAsync(string baseUrl, string userToken, string itemId, CatalogItemUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(new HttpMethod("PATCH"), CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/items/{Uri.EscapeDataString(itemId)}"), userToken, request, siteId, CatalogJsonMapper.ParseSingleItem, ct);

    public Task<Result> DeleteItemAsync(string baseUrl, string userToken, string itemId, string? siteId, CancellationToken ct = default) =>
        SendDeleteAsync(CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/items/{Uri.EscapeDataString(itemId)}"), userToken, siteId, ct);

    public Task<Result<CategoryResponse>> CreateCategoryAsync(string baseUrl, string userToken, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(HttpMethod.Post, CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/categories"), userToken, request, siteId, CatalogJsonMapper.ParseSingleCategory, ct);

    public Task<Result<CategoryResponse>> UpdateCategoryAsync(string baseUrl, string userToken, string categoryId, CatalogCategoryUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(new HttpMethod("PATCH"), CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/categories/{Uri.EscapeDataString(categoryId)}"), userToken, request, siteId, CatalogJsonMapper.ParseSingleCategory, ct);

    public Task<Result> DeleteCategoryAsync(string baseUrl, string userToken, string categoryId, string? siteId, CancellationToken ct = default) =>
        SendDeleteAsync(CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/categories/{Uri.EscapeDataString(categoryId)}"), userToken, siteId, ct);

    public Task<Result<UnitResponse>> CreateUnitAsync(string baseUrl, string userToken, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(HttpMethod.Post, CatalogJsonMapper.BuildUri(baseUrl, "/api/v1/catalog/admin/units"), userToken, request, siteId, CatalogJsonMapper.ParseSingleUnit, ct);

    public Task<Result<UnitResponse>> UpdateUnitAsync(string baseUrl, string userToken, string unitId, CatalogUnitUpsertRequest request, string? siteId, CancellationToken ct = default) =>
        SendMutationAsync(new HttpMethod("PATCH"), CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/units/{Uri.EscapeDataString(unitId)}"), userToken, request, siteId, CatalogJsonMapper.ParseSingleUnit, ct);

    public Task<Result> DeleteUnitAsync(string baseUrl, string userToken, string unitId, string? siteId, CancellationToken ct = default) =>
        SendDeleteAsync(CatalogJsonMapper.BuildUri(baseUrl, $"/api/v1/catalog/admin/units/{Uri.EscapeDataString(unitId)}"), userToken, siteId, ct);

    // Batch operations (stub implementations)
    public Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchCreateItemsAsync(string baseUrl, string userToken, BatchItemCreateRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("BatchCreateItemsAsync not implemented yet.");
    
    public Task<Result<IReadOnlyList<CatalogItemResponse>>> BatchUpdateItemsAsync(string baseUrl, string userToken, BatchItemUpdateRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("BatchUpdateItemsAsync not implemented yet.");
    
    public Task<Result<BatchOperationResult>> BatchDeactivateItemsAsync(string baseUrl, string userToken, BatchItemDeactivateRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("BatchDeactivateItemsAsync not implemented yet.");
    
    public Task<Result<BatchOperationResult>> BatchDeleteInactiveItemsAsync(string baseUrl, string userToken, BatchItemDeleteInactiveRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("BatchDeleteInactiveItemsAsync not implemented yet.");
    
    public Task<Result<BatchPreviewResult>> PreviewItemsAsync(string baseUrl, string userToken, BatchPreviewRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("PreviewItemsAsync not implemented yet.");
    
    public Task<Result<SyncDeltaResponse>> GetSyncDeltaAsync(string baseUrl, string userToken, SyncDeltaRequest request, string? siteId, CancellationToken ct = default)
        => throw new NotImplementedException("GetSyncDeltaAsync not implemented yet.");

    private async Task<Result<IReadOnlyList<T>>> SendListRequestAsync<T>(string uri, string userToken, string? siteId, Func<string, IReadOnlyList<T>> parser, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userToken))
        {
            return Result<IReadOnlyList<T>>.Failure("User token is not configured.", "sync_user_token_missing");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        CatalogJsonMapper.AddUserHeaders(request, userToken, siteId);
        return await SendAsync(request, parser, ct);
    }

    private async Task<Result<T>> SendMutationAsync<T>(HttpMethod method, string uri, string userToken, object payload, string? siteId, Func<string, T> parser, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userToken))
        {
            return Result<T>.Failure("User token is not configured.", "sync_user_token_missing");
        }

        using var request = new HttpRequestMessage(method, uri)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        CatalogJsonMapper.AddUserHeaders(request, userToken, siteId);
        return await SendAsync(request, parser, ct);
    }

    private async Task<Result> SendDeleteAsync(string uri, string userToken, string? siteId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userToken))
        {
            return Result.Failure("User token is not configured.", "sync_user_token_missing");
        }

        using var request = new HttpRequestMessage(HttpMethod.Delete, uri);
        CatalogJsonMapper.AddUserHeaders(request, userToken, siteId);

        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return Result.Failure("Unauthorized while mutating catalog.", "sync_unauthorized");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result.Failure(BuildHttpError(response.StatusCode, body), "sync_catalog_admin_http_error");
            }

            return Result.Success();
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "Catalog admin delete timed out. Uri={Uri}", uri);
            return Result.Failure($"Timeout while calling catalog admin endpoint: {exception.Message}", "sync_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Catalog admin delete failed. Uri={Uri}", uri);
            return Result.Failure($"Network error while calling catalog admin endpoint: {exception.Message}", "sync_network_error");
        }
    }

    private async Task<Result<T>> SendAsync<T>(HttpRequestMessage request, Func<string, T> parser, CancellationToken ct)
    {
        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return Result<T>.Failure("Unauthorized while mutating catalog.", "sync_unauthorized");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result<T>.Failure(BuildHttpError(response.StatusCode, body), "sync_catalog_admin_http_error");
            }

            return Result<T>.Success(parser(body));
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "Catalog admin request timed out. Uri={Uri}", request.RequestUri);
            return Result<T>.Failure($"Timeout while calling catalog admin endpoint: {exception.Message}", "sync_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Catalog admin request failed. Uri={Uri}", request.RequestUri);
            return Result<T>.Failure($"Network error while calling catalog admin endpoint: {exception.Message}", "sync_network_error");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Catalog admin JSON invalid. Uri={Uri}", request.RequestUri);
            return Result<T>.Failure($"Invalid catalog admin JSON: {exception.Message}", "sync_invalid_json");
        }
    }

    private static string BuildHttpError(HttpStatusCode statusCode, string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return $"Catalog admin returned {(int)statusCode}.";
        }

        var preview = body.Length > 220 ? body[..220] : body;
        return $"Catalog admin returned {(int)statusCode}: {preview}";
    }
}