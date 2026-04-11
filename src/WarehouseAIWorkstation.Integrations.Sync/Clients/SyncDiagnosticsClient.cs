using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public sealed class SyncDiagnosticsClient : ISyncDiagnosticsClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SyncDiagnosticsClient> _logger;

    public SyncDiagnosticsClient(
        HttpClient httpClient,
        ILogger<SyncDiagnosticsClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public Task<Result<SyncCheckResult>> CheckHealthAsync(string baseUrl, CancellationToken ct = default) =>
        SendCheckAsync(baseUrl, "/api/v1/health", "health", ct);

    public Task<Result<SyncCheckResult>> CheckReadyAsync(string baseUrl, CancellationToken ct = default) =>
        SendCheckAsync(baseUrl, "/api/v1/ready", "ready", ct);

    public async Task<Result<SyncAuthIdentityResult>> CheckAuthContextAsync(
        string baseUrl,
        string userToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userToken))
        {
            _logger.LogWarning("Sync diagnostics auth/context validation failed. BaseUrl={BaseUrl}, UserToken={UserToken}", baseUrl, LogSanitizer.SecretPresence(userToken));
            return Result<SyncAuthIdentityResult>.Failure("AI user token is not configured.", "sync_auth_token_missing");
        }

        var uri = BuildUri(baseUrl, "/api/v1/auth/context");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Add("X-User-Token", userToken);

        _logger.LogInformation(
            "Sync diagnostics started. CheckType=auth/context, BaseUrl={BaseUrl}, Endpoint={Endpoint}, UserToken={UserToken}",
            baseUrl,
            uri,
            LogSanitizer.SecretPresence(userToken));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Sync diagnostics failed. CheckType=auth/context, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                    baseUrl,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    LogSanitizer.Preview(body, 1000));

                return Result<SyncAuthIdentityResult>.Failure(
                    $"Sync auth context returned {(int)response.StatusCode}.",
                    "sync_auth_http_error");
            }

            var result = ParseAuthResult(body, (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
            _logger.LogInformation(
                "Sync diagnostics succeeded. CheckType=auth/context, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, Username={Username}, Role={Role}, IsRoot={IsRoot}",
                baseUrl,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                result.Username,
                result.Role,
                result.IsRoot);
            _logger.LogDebug("Sync auth/context response preview: {ResponsePreview}", LogSanitizer.Preview(body, 500));

            return Result<SyncAuthIdentityResult>.Success(result);
        }
        catch (TaskCanceledException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics timed out. CheckType=auth/context, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncAuthIdentityResult>.Failure($"Timeout while checking auth context: {exception.Message}", "sync_auth_timeout");
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics network error. CheckType=auth/context, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncAuthIdentityResult>.Failure($"Network error while checking auth context: {exception.Message}", "sync_auth_network_error");
        }
        catch (JsonException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics invalid JSON. CheckType=auth/context, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncAuthIdentityResult>.Failure($"Invalid auth context JSON: {exception.Message}", "sync_auth_invalid_json");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics failed unexpectedly. CheckType=auth/context, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncAuthIdentityResult>.Failure($"Auth context check failed: {exception.Message}", "sync_auth_failed");
        }
    }

    private async Task<Result<SyncCheckResult>> SendCheckAsync(
        string baseUrl,
        string path,
        string checkType,
        CancellationToken ct)
    {
        var uri = BuildUri(baseUrl, path);
        _logger.LogInformation(
            "Sync diagnostics started. CheckType={CheckType}, BaseUrl={BaseUrl}, Endpoint={Endpoint}",
            checkType,
            baseUrl,
            uri);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await _httpClient.GetAsync(uri, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            stopwatch.Stop();

            var result = new SyncCheckResult
            {
                IsAvailable = response.IsSuccessStatusCode,
                StatusCode = (int)response.StatusCode,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                Message = response.IsSuccessStatusCode ? "Check completed successfully." : $"HTTP {(int)response.StatusCode}",
                RawBody = body
            };

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "Sync diagnostics succeeded. CheckType={CheckType}, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}",
                    checkType,
                    baseUrl,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds);
                _logger.LogDebug("Sync diagnostics response preview. CheckType={CheckType}, ResponsePreview={ResponsePreview}", checkType, LogSanitizer.Preview(body, 500));

                return Result<SyncCheckResult>.Success(result);
            }

            _logger.LogWarning(
                "Sync diagnostics failed. CheckType={CheckType}, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                checkType,
                baseUrl,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                LogSanitizer.Preview(body, 1000));

            return Result<SyncCheckResult>.Failure(result.Message, "sync_http_error");
        }
        catch (TaskCanceledException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics timed out. CheckType={CheckType}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                checkType,
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncCheckResult>.Failure($"Timeout while calling {path}: {exception.Message}", "sync_timeout");
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics network error. CheckType={CheckType}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                checkType,
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncCheckResult>.Failure($"Sync server network error: {exception.Message}", "sync_network_error");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Sync diagnostics failed unexpectedly. CheckType={CheckType}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                checkType,
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<SyncCheckResult>.Failure($"Sync server check failed: {exception.Message}", "sync_check_failed");
        }
    }

    private static SyncAuthIdentityResult ParseAuthResult(string body, int statusCode, long latencyMs)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        return new SyncAuthIdentityResult
        {
            IsAuthorized = true,
            StatusCode = statusCode,
            LatencyMs = latencyMs,
            Message = "Auth context received.",
            Username = TryGetNestedString(root, "user", "username", "userName", "login")
                ?? TryGetString(root, "username")
                ?? TryGetString(root, "userName"),
            Role = TryGetString(root, "role"),
            IsRoot = TryGetBoolean(root, "is_root") ?? TryGetBoolean(root, "isRoot"),
            AllowedTools = TryGetArray(root, "allowedTools")
                ?? TryGetObject(root, "permissions_summary")
                ?? TryGetObject(root, "permissionsSummary"),
            RawBody = body
        };
    }

    private static string BuildUri(string baseUrl, string path)
    {
        return $"{baseUrl.TrimEnd('/')}{path}";
    }

    private static string? TryGetString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }

    private static bool? TryGetBoolean(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) && element.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? element.GetBoolean()
            : null;
    }

    private static string? TryGetNestedString(JsonElement root, string propertyName, params string[] nestedPropertyNames)
    {
        if (!root.TryGetProperty(propertyName, out var nestedObject) || nestedObject.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var nestedPropertyName in nestedPropertyNames)
        {
            if (nestedObject.TryGetProperty(nestedPropertyName, out var nestedValue) && nestedValue.ValueKind == JsonValueKind.String)
            {
                return nestedValue.GetString();
            }
        }

        return null;
    }

    private static string? TryGetArray(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var values = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { } value)
            {
                values.Add(value);
            }
        }

        return values.Count > 0 ? string.Join(", ", values) : null;
    }

    private static string? TryGetObject(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return element.GetRawText();
    }
}
