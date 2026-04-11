using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Integrations.Sync.Serialization;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

public sealed class BootstrapSyncClient : IBootstrapSyncClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BootstrapSyncClient> _logger;

    public BootstrapSyncClient(
        IHttpClientFactory httpClientFactory,
        ILogger<BootstrapSyncClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<Result<BootstrapSyncResult>> RunInitialSetupAsync(
        string baseUrl,
        string rootUserToken,
        string deviceToken,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Bootstrap sync started. BaseUrl={BaseUrl}", baseUrl);

        var normalizedBase = baseUrl.TrimEnd('/');
        var bootstrapUrl = $"{normalizedBase}/api/v1/bootstrap/sync";

        using var httpClient = _httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-User-Token", rootUserToken);
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-Device-Token", deviceToken);

        try
        {
            using var content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            using var response = await httpClient.PostAsync(bootstrapUrl, content, ct);
            var rawBody = await response.Content.ReadAsStringAsync(ct);

            _logger.LogInformation(
                "Bootstrap sync HTTP response. StatusCode={StatusCode}, BodyLength={BodyLength}",
                (int)response.StatusCode,
                rawBody.Length);

            if (!response.IsSuccessStatusCode)
            {
                var errorMessage = $"Bootstrap sync returned HTTP {(int)response.StatusCode} {response.ReasonPhrase}.";
                return Result<BootstrapSyncResult>.Failure(errorMessage, "bootstrap_sync_http_error");
            }

            BootstrapSyncResponse? payload;
            try
            {
                payload = JsonSerializer.Deserialize<BootstrapSyncResponse>(rawBody, JsonDefaults.Options);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize bootstrap sync response. Body={Body}", rawBody);
                return Result<BootstrapSyncResult>.Failure(
                    "Bootstrap sync returned an invalid JSON response.",
                    "bootstrap_sync_json_error");
            }

            if (payload is null)
            {
                return Result<BootstrapSyncResult>.Failure(
                    "Bootstrap sync returned an empty payload.",
                    "bootstrap_sync_empty_payload");
            }

            if (!payload.IsRoot)
            {
                return Result<BootstrapSyncResult>.Failure(
                    "Initial setup is allowed only for a root user.",
                    "bootstrap_root_required");
            }

            if (!payload.DeviceRegistered)
            {
                return Result<BootstrapSyncResult>.Failure(
                    "Device is not registered. Bootstrap sync requires a valid device context.",
                    "bootstrap_device_not_registered");
            }

            var rootIdentity = ResolveRootIdentity(payload.RootUser, payload.RootRole);

            _logger.LogInformation(
                "Bootstrap sync finished successfully. RootIdentity={RootIdentity}, ServerTime={ServerTime}, ProtocolVersion={ProtocolVersion}",
                rootIdentity,
                payload.ServerTime,
                payload.ProtocolVersion);

            return Result<BootstrapSyncResult>.Success(new BootstrapSyncResult
            {
                IsSuccess = true,
                Message = payload.Message ?? "Bootstrap sync completed successfully.",
                RootUserIdentity = rootIdentity,
                ServerTime = payload.ServerTime,
                ProtocolVersion = payload.ProtocolVersion,
                DeviceContext = payload.DeviceId,
                RawBody = rawBody
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Bootstrap sync HTTP request failed.");
            return Result<BootstrapSyncResult>.Failure(
                $"Bootstrap sync HTTP error: {ex.Message}",
                "bootstrap_sync_http_error");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Bootstrap sync request timed out.");
            return Result<BootstrapSyncResult>.Failure(
                "Bootstrap sync request timed out.",
                "bootstrap_sync_timeout");
        }
    }

    private static string? ResolveRootIdentity(string? username, string? role)
    {
        if (!string.IsNullOrWhiteSpace(username))
        {
            return username;
        }

        return string.IsNullOrWhiteSpace(role) ? null : role;
    }
}
