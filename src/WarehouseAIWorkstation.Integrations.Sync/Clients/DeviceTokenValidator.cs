using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

/// <summary>
/// Валидация Device Token через POST /ping с X-Device-Token header.
/// </summary>
public sealed class DeviceTokenValidator : IDeviceTokenValidator
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DeviceTokenValidator> _logger;

    public DeviceTokenValidator(
        HttpClient httpClient,
        ILogger<DeviceTokenValidator> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<DeviceTokenValidationResult>> ValidateAsync(
        string baseUrl,
        string deviceToken,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(deviceToken))
        {
            _logger.LogWarning("Device token validation aborted: token is empty.");
            return Result<DeviceTokenValidationResult>.Failure(
                "Device Token не указан.",
                "device_token_missing");
        }

        var uri = BuildUri(baseUrl, "/api/v1/ping");
        var payload = new
        {
            site_id = (string?)null,
            device_id = (string?)null,
            last_server_seq = 0,
            outbox_count = 0,
            client_time = DateTimeOffset.UtcNow.ToString("O")
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Headers.Add("X-Device-Token", deviceToken);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        _logger.LogInformation(
            "Device token validation started. BaseUrl={BaseUrl}, DeviceToken={DeviceToken}",
            baseUrl,
            LogSanitizer.SecretPresence(deviceToken));

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Device token validation failed. BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                    baseUrl,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    LogSanitizer.Preview(body, 500));

                return Result<DeviceTokenValidationResult>.Failure(
                    $"Device Token отклонён сервером (HTTP {(int)response.StatusCode}).",
                    "device_token_rejected");
            }

            _logger.LogInformation(
                "Device token validation succeeded. BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}",
                baseUrl,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds);

            return Result<DeviceTokenValidationResult>.Success(new DeviceTokenValidationResult
            {
                IsValid = true,
                StatusCode = (int)response.StatusCode,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                Message = "Device Token подтверждён сервером.",
                RawBody = body
            });
        }
        catch (TaskCanceledException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Device token validation timed out. BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<DeviceTokenValidationResult>.Failure(
                $"Превышено время ожидания подтверждения Device Token: {exception.Message}",
                "device_token_timeout");
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Device token validation network error. BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<DeviceTokenValidationResult>.Failure(
                $"Сетевая ошибка при проверке Device Token: {exception.Message}",
                "device_token_network_error");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "Device token validation failed unexpectedly. BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                baseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<DeviceTokenValidationResult>.Failure(
                $"Ошибка проверки Device Token: {exception.Message}",
                "device_token_validation_failed");
        }
    }

    private static string BuildUri(string baseUrl, string path)
    {
        return $"{baseUrl.TrimEnd('/')}{path}";
    }
}
