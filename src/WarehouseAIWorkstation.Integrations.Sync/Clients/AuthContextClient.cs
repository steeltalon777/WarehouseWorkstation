using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public sealed class AuthContextClient : IAuthContextClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AuthContextClient> _logger;

    public AuthContextClient(HttpClient httpClient, ILogger<AuthContextClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<AuthContextResponse>> GetAuthContextAsync(string baseUrl, string userToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return Result<AuthContextResponse>.Failure("Sync Base URL is not configured.", "sync_base_url_missing");
        }

        if (string.IsNullOrWhiteSpace(userToken))
        {
            return Result<AuthContextResponse>.Failure("AI Sync user token is not configured.", "sync_user_token_missing");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl.TrimEnd('/')}/api/v1/auth/context");
        request.Headers.Add("X-User-Token", userToken);

        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return Result<AuthContextResponse>.Failure("Unauthorized while reading auth context.", "sync_unauthorized");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result<AuthContextResponse>.Failure(
                    $"Sync auth context returned {(int)response.StatusCode}.",
                    "sync_auth_http_error");
            }

            return Result<AuthContextResponse>.Success(Parse(body));
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "Auth context request timed out");
            return Result<AuthContextResponse>.Failure($"Timeout while calling auth context: {exception.Message}", "sync_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Auth context request failed");
            return Result<AuthContextResponse>.Failure($"Network error while calling auth context: {exception.Message}", "sync_network_error");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Invalid auth context JSON");
            return Result<AuthContextResponse>.Failure($"Invalid auth context JSON: {exception.Message}", "sync_invalid_json");
        }
    }

    private static AuthContextResponse Parse(string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var availableSites = GetSites(root);

        return new AuthContextResponse
        {
            Username = TryGetNestedString(root, "user", "username", "userName", "login") ?? GetString(root, "username", "userName", "login"),
            Role = GetString(root, "role"),
            IsRoot = GetBool(root, "is_root", "isRoot"),
            DefaultSiteId = TryGetNestedString(root, "default_site", "id", "site_id")
                ?? TryGetNestedString(root, "defaultSite", "id", "site_id"),
            DefaultSiteName = TryGetNestedString(root, "default_site", "name")
                ?? TryGetNestedString(root, "defaultSite", "name")
                ?? GetString(root, "default_site_name", "defaultSiteName"),
            AvailableSites = availableSites,
            AvailableSiteNames = availableSites.Select(site => site.Name).Where(name => !string.IsNullOrWhiteSpace(name)).ToArray()
        };
    }

    private static IReadOnlyList<AuthContextSiteResponse> GetSites(JsonElement root)
    {
        if (TryGetArray(root, "available_sites", out var sites)
            || TryGetArray(root, "sites", out sites)
            || TryGetArray(root, "availableSites", out sites))
        {
            return sites.EnumerateArray()
                .Select(site => new AuthContextSiteResponse
                {
                    Id = TryGetNestedString(site, "site", "id", "site_id")
                        ?? GetString(site, "id", "site_id"),
                    Name = TryGetNestedString(site, "site", "name", "title")
                        ?? GetString(site, "name", "title")
                })
                .Where(site => !string.IsNullOrWhiteSpace(site.Name))
                .ToArray();
        }

        return Array.Empty<AuthContextSiteResponse>();
    }

    private static bool TryGetArray(JsonElement root, string propertyName, out JsonElement value)
    {
        if (root.TryGetProperty(propertyName, out value) && value.ValueKind == JsonValueKind.Array)
        {
            return true;
        }

        value = default;
        return false;
    }

    private static string GetString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String)
            {
                return element.GetString() ?? string.Empty;
            }
        }

        return string.Empty;
    }

    private static bool GetBool(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var element) && element.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                return element.GetBoolean();
            }
        }

        return false;
    }

    private static string? TryGetNestedString(JsonElement root, string propertyName, params string[] nestedPropertyNames)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var nestedPropertyName in nestedPropertyNames)
        {
            if (element.TryGetProperty(nestedPropertyName, out var nested) && nested.ValueKind == JsonValueKind.String)
            {
                return nested.GetString();
            }
        }

        return null;
    }
}
