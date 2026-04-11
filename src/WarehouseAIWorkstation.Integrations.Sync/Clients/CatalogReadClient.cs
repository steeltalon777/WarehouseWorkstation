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
            BuildUri(baseUrl, "/api/v1/catalog/read/items", new Dictionary<string, object?>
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
            BuildUri(baseUrl, "/api/v1/catalog/read/categories", new Dictionary<string, object?>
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
            BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/items", new Dictionary<string, object?>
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
            BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/children", new Dictionary<string, object?>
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
            BuildUri(baseUrl, $"/api/v1/catalog/read/categories/{categoryId}/parent-chain", new Dictionary<string, object?>
            {
                ["site_id"] = siteId
            }),
            userToken,
            ParseCategories,
            ct);

    public Task<Result<IReadOnlyList<UnitResponse>>> GetUnitsAsync(string baseUrl, string userToken, string? updatedAfter, int? limit, int? siteId, CancellationToken ct = default) =>
        SendListRequestAsync(
            BuildUri(baseUrl, "/api/v1/catalog/units", new Dictionary<string, object?>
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
            BuildUri(baseUrl, "/api/v1/catalog/sites", new Dictionary<string, object?>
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
        request.Headers.Add("X-User-Token", userToken);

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

    private static IReadOnlyList<CatalogItemResponse> ParseItems(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement)
            .Select(item => new CatalogItemResponse
            {
                Id = GetString(item, "id", "item_id"),
                Name = GetString(item, "name", "title"),
                Sku = GetOptionalString(item, "sku", "code", "article"),
                CategoryName = GetOptionalString(item, "category_name", "categoryName"),
                UnitName = GetOptionalString(item, "unit_name", "unitName"),
                IsActive = GetBoolean(item, "is_active", "isActive", "active", defaultValue: true)
            })
            .ToArray();
    }

    private static IReadOnlyList<CategoryResponse> ParseCategories(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement)
            .Select(item =>
            {
                var id = GetString(item, "id", "category_id");
                if (string.IsNullOrWhiteSpace(id))
                {
                    id = TryGetNestedString(item, "category", "id", "category_id") ?? string.Empty;
                }

                var name = GetString(item, "name", "title", "category_name");
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = TryGetNestedString(item, "category", "name", "title") ?? string.Empty;
                }

                return new CategoryResponse
                {
                    Id = id,
                    Name = name,
                    ParentName = GetOptionalString(item, "parent_name", "parentName", "parent_category_name")
                        ?? TryGetNestedString(item, "parent", "name", "title"),
                    IsActive = GetBoolean(item, "is_active", "isActive", "active", defaultValue: true)
                };
            })
            .ToArray();
    }

    private static IReadOnlyList<UnitResponse> ParseUnits(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement)
            .Select(item => new UnitResponse
            {
                Id = GetString(item, "id", "unit_id"),
                Name = GetString(item, "name", "title"),
                Symbol = GetOptionalString(item, "symbol", "short_name", "shortName"),
                IsActive = GetBoolean(item, "is_active", "isActive", "active", defaultValue: true)
            })
            .ToArray();
    }

    private static IReadOnlyList<SiteResponse> ParseSites(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement)
            .Select(item => new SiteResponse
            {
                Id = GetString(item, "id", "site_id"),
                Name = GetString(item, "name", "title"),
                IsActive = GetBoolean(item, "is_active", "isActive", "active", defaultValue: true)
            })
            .ToArray();
    }

    private static IEnumerable<JsonElement> EnumeratePayload(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray().ToArray();
        }

        foreach (var propertyName in new[] { "items", "data", "results", "categories", "units", "sites", "parent_chain_summary" })
        {
            if (root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Array)
            {
                return property.EnumerateArray().ToArray();
            }
        }

        return Array.Empty<JsonElement>();
    }

    private static string BuildUri(string baseUrl, string path, IReadOnlyDictionary<string, object?> query)
    {
        var parts = query
            .Where(pair => pair.Value is not null && !string.IsNullOrWhiteSpace(pair.Value.ToString()))
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(ToQueryString(pair.Value!))}")
            .ToArray();

        var uri = $"{baseUrl.TrimEnd('/')}{path}";
        return parts.Length == 0 ? uri : $"{uri}?{string.Join("&", parts)}";
    }

    private static string ToQueryString(object value)
    {
        return value switch
        {
            bool flag => flag ? "true" : "false",
            _ => value.ToString() ?? string.Empty
        };
    }

    private static string GetString(JsonElement item, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (item.TryGetProperty(propertyName, out var value))
            {
                if (value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString() ?? string.Empty;
                }

                if (value.ValueKind == JsonValueKind.Number)
                {
                    return value.ToString();
                }
            }
        }

        return string.Empty;
    }

    private static string? GetOptionalString(JsonElement item, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (item.TryGetProperty(propertyName, out var value))
            {
                if (value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }

                if (value.ValueKind == JsonValueKind.Number)
                {
                    return value.ToString();
                }
            }
        }

        return null;
    }

    private static string? TryGetNestedString(JsonElement item, string propertyName, params string[] nestedPropertyNames)
    {
        if (!item.TryGetProperty(propertyName, out var nestedObject) || nestedObject.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var nestedPropertyName in nestedPropertyNames)
        {
            if (!nestedObject.TryGetProperty(nestedPropertyName, out var nestedValue))
            {
                continue;
            }

            if (nestedValue.ValueKind == JsonValueKind.String)
            {
                return nestedValue.GetString();
            }

            if (nestedValue.ValueKind == JsonValueKind.Number)
            {
                return nestedValue.ToString();
            }
        }

        return null;
    }

    private static bool GetBoolean(JsonElement item, string firstPropertyName, string secondPropertyName, string thirdPropertyName, bool defaultValue)
    {
        foreach (var propertyName in new[] { firstPropertyName, secondPropertyName, thirdPropertyName })
        {
            if (item.TryGetProperty(propertyName, out var value))
            {
                if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                {
                    return value.GetBoolean();
                }

                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
                {
                    return number != 0;
                }
            }
        }

        return defaultValue;
    }
}
