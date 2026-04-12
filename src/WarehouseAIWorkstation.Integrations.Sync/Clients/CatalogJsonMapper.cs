using System.Text.Json;
using WarehouseAIWorkstation.Integrations.Sync.Models;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

internal static class CatalogJsonMapper
{
    public static IReadOnlyList<CatalogItemResponse> ParseItems(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement, "items", "data", "results")
            .Select(ParseItem)
            .ToArray();
    }

    public static IReadOnlyList<CategoryResponse> ParseCategories(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement, "categories", "items", "data", "results", "parent_chain_summary")
            .Select(ParseCategory)
            .ToArray();
    }

    public static IReadOnlyList<UnitResponse> ParseUnits(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement, "units", "items", "data", "results")
            .Select(ParseUnit)
            .ToArray();
    }

    public static IReadOnlyList<SiteResponse> ParseSites(string body)
    {
        using var document = JsonDocument.Parse(body);
        return EnumeratePayload(document.RootElement, "sites", "items", "data", "results")
            .Select(item => new SiteResponse
            {
                Id = GetString(item, "id", "site_id"),
                Name = GetString(item, "name", "title"),
                IsActive = GetBoolean(item, new[] { "is_active", "isActive", "active" }, true)
            })
            .ToArray();
    }

    public static CatalogItemResponse ParseSingleItem(string body)
    {
        using var document = JsonDocument.Parse(body);
        return ParseItem(ExtractSingle(document.RootElement, "item"));
    }

    public static CategoryResponse ParseSingleCategory(string body)
    {
        using var document = JsonDocument.Parse(body);
        return ParseCategory(ExtractSingle(document.RootElement, "category"));
    }

    public static UnitResponse ParseSingleUnit(string body)
    {
        using var document = JsonDocument.Parse(body);
        return ParseUnit(ExtractSingle(document.RootElement, "unit"));
    }

    public static string BuildUri(string baseUrl, string path, IReadOnlyDictionary<string, object?>? query = null)
    {
        if (query is null || query.Count == 0)
        {
            return $"{baseUrl.TrimEnd('/')}{path}";
        }

        var parts = query
            .Where(pair => pair.Value is not null && !string.IsNullOrWhiteSpace(pair.Value.ToString()))
            .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(ToQueryString(pair.Value!))}")
            .ToArray();

        var uri = $"{baseUrl.TrimEnd('/')}{path}";
        return parts.Length == 0 ? uri : $"{uri}?{string.Join("&", parts)}";
    }

    public static void AddUserHeaders(HttpRequestMessage request, string userToken, string? siteId = null)
    {
        request.Headers.Add("X-User-Token", userToken);
        if (!string.IsNullOrWhiteSpace(siteId))
        {
            request.Headers.Add("X-Site-Id", siteId);
        }
    }

    private static CatalogItemResponse ParseItem(JsonElement item)
    {
        return new CatalogItemResponse
        {
            Id = GetString(item, "id", "item_id"),
            Name = GetString(item, "name", "title"),
            Sku = GetOptionalString(item, "sku", "code", "article"),
            CategoryId = GetOptionalString(item, "category_id", "categoryId")
                ?? TryGetNestedString(item, "category", "id", "category_id"),
            CategoryName = GetOptionalString(item, "category_name", "categoryName")
                ?? TryGetNestedString(item, "category", "name", "title"),
            UnitId = GetOptionalString(item, "unit_id", "unitId")
                ?? TryGetNestedString(item, "unit", "id", "unit_id"),
            UnitName = GetOptionalString(item, "unit_name", "unitName")
                ?? TryGetNestedString(item, "unit", "name", "title"),
            Description = GetOptionalString(item, "description"),
            IsActive = GetBoolean(item, new[] { "is_active", "isActive", "active" }, true),
            IsDeleted = GetBoolean(item, new[] { "is_deleted", "isDeleted", "deleted" }, false)
        };
    }

    private static CategoryResponse ParseCategory(JsonElement item)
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
            Code = GetOptionalString(item, "code"),
            ParentId = GetOptionalString(item, "parent_id", "parentId")
                ?? TryGetNestedString(item, "parent", "id", "category_id"),
            ParentName = GetOptionalString(item, "parent_name", "parentName", "parent_category_name")
                ?? TryGetNestedString(item, "parent", "name", "title"),
            SortOrder = GetInt32(item, "sort_order", "sortOrder"),
            IsActive = GetBoolean(item, new[] { "is_active", "isActive", "active" }, true),
            IsDeleted = GetBoolean(item, new[] { "is_deleted", "isDeleted", "deleted" }, false)
        };
    }

    private static UnitResponse ParseUnit(JsonElement item)
    {
        return new UnitResponse
        {
            Id = GetString(item, "id", "unit_id"),
            Name = GetString(item, "name", "title"),
            Symbol = GetOptionalString(item, "symbol", "short_name", "shortName"),
            SortOrder = GetInt32(item, "sort_order", "sortOrder"),
            IsActive = GetBoolean(item, new[] { "is_active", "isActive", "active" }, true),
            IsDeleted = GetBoolean(item, new[] { "is_deleted", "isDeleted", "deleted" }, false)
        };
    }

    private static JsonElement ExtractSingle(JsonElement root, string propertyName)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty(propertyName, out var nested) && nested.ValueKind == JsonValueKind.Object)
        {
            return nested;
        }

        return root;
    }

    private static IEnumerable<JsonElement> EnumeratePayload(JsonElement root, params string[] propertyNames)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray().ToArray();
        }

        foreach (var propertyName in propertyNames)
        {
            if (root.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.Array)
            {
                return property.EnumerateArray().ToArray();
            }
        }

        return Array.Empty<JsonElement>();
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

    private static bool GetBoolean(JsonElement item, IEnumerable<string> propertyNames, bool defaultValue)
    {
        foreach (var propertyName in propertyNames)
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

    private static int GetInt32(JsonElement item, params string[] propertyNames)
    {
        foreach (var propertyName in propertyNames)
        {
            if (!item.TryGetProperty(propertyName, out var value))
            {
                continue;
            }

            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            {
                return number;
            }

            if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out number))
            {
                return number;
            }
        }

        return 0;
    }
}
