using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public sealed class OpenAiCompatibleDiagnosticsClient : IAiProviderDiagnosticsClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAiCompatibleDiagnosticsClient> _logger;

    public OpenAiCompatibleDiagnosticsClient(
        HttpClient httpClient,
        ILogger<OpenAiCompatibleDiagnosticsClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<AiProviderCheckResult>> CheckConnectionAsync(
        AiProviderDiagnosticsRequest request,
        CancellationToken ct = default)
    {
        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            _logger.LogWarning("AI provider diagnostics validation failed. ErrorCode={ErrorCode}, Error={Error}", validation.ErrorCode, validation.Error);
            return Result<AiProviderCheckResult>.Failure(validation.Error!, validation.ErrorCode);
        }

        var uri = BuildModelsUri(request.BaseUrl);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, uri);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

        _logger.LogInformation(
            "AI provider diagnostics started. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, Endpoint={Endpoint}",
            request.ProviderType,
            request.BaseUrl,
            request.Model,
            uri);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await _httpClient.SendAsync(httpRequest, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            stopwatch.Stop();

            var result = new AiProviderCheckResult
            {
                IsAvailable = response.IsSuccessStatusCode,
                StatusCode = (int)response.StatusCode,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                Message = response.IsSuccessStatusCode
                    ? $"Model catalog endpoint is reachable. Target model: {request.Model}"
                    : $"AI provider returned {(int)response.StatusCode}.",
                RawBody = body
            };

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "AI provider diagnostics succeeded. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, StatusCode={StatusCode}, LatencyMs={LatencyMs}",
                    request.ProviderType,
                    request.BaseUrl,
                    request.Model,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds);
                _logger.LogDebug("AI provider diagnostics response preview: {ResponsePreview}", LogSanitizer.Preview(body, 500));

                return Result<AiProviderCheckResult>.Success(result);
            }

            _logger.LogWarning(
                "AI provider diagnostics failed. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                LogSanitizer.Preview(body, 1000));

            return Result<AiProviderCheckResult>.Failure(result.Message, "ai_http_error");
        }
        catch (TaskCanceledException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI provider diagnostics timed out. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                stopwatch.ElapsedMilliseconds);
            return Result<AiProviderCheckResult>.Failure($"Timeout while checking AI provider: {exception.Message}", "ai_timeout");
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI provider diagnostics network error. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                stopwatch.ElapsedMilliseconds);
            return Result<AiProviderCheckResult>.Failure($"Network error while checking AI provider: {exception.Message}", "ai_network_error");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI provider diagnostics failed unexpectedly. Provider={Provider}, BaseUrl={BaseUrl}, Model={Model}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                stopwatch.ElapsedMilliseconds);
            return Result<AiProviderCheckResult>.Failure($"AI provider diagnostics failed: {exception.Message}", "ai_check_failed");
        }
    }

    public async Task<Result<IReadOnlyList<string>>> GetModelsAsync(
        AiProviderDiagnosticsRequest request,
        CancellationToken ct = default)
    {
        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            _logger.LogWarning("AI model catalog validation failed. ErrorCode={ErrorCode}, Error={Error}", validation.ErrorCode, validation.Error);
            return Result<IReadOnlyList<string>>.Failure(validation.Error!, validation.ErrorCode);
        }

        var uri = BuildModelsUri(request.BaseUrl);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Get, uri);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

        _logger.LogInformation(
            "AI model catalog request started. Provider={Provider}, BaseUrl={BaseUrl}, Endpoint={Endpoint}",
            request.ProviderType,
            request.BaseUrl,
            uri);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var response = await _httpClient.SendAsync(httpRequest, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            stopwatch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AI model catalog request failed. Provider={Provider}, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                    request.ProviderType,
                    request.BaseUrl,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    LogSanitizer.Preview(body, 1000));

                return Result<IReadOnlyList<string>>.Failure(
                    $"Failed to load model list. AI provider returned {(int)response.StatusCode}.",
                    "ai_http_error");
            }

            var models = ParseModelIds(body);
            if (models.Count == 0)
            {
                _logger.LogWarning(
                    "AI model catalog request returned no models. Provider={Provider}, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, BodyPreview={BodyPreview}",
                    request.ProviderType,
                    request.BaseUrl,
                    (int)response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    LogSanitizer.Preview(body, 1000));

                return Result<IReadOnlyList<string>>.Failure("AI provider returned an empty model list.", "ai_models_empty");
            }

            _logger.LogInformation(
                "AI model catalog request succeeded. Provider={Provider}, BaseUrl={BaseUrl}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, ModelCount={ModelCount}",
                request.ProviderType,
                request.BaseUrl,
                (int)response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                models.Count);
            _logger.LogDebug("AI model catalog preview: {ModelsPreview}", string.Join(", ", models.Take(20)));

            return Result<IReadOnlyList<string>>.Success(models);
        }
        catch (TaskCanceledException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI model catalog request timed out. Provider={Provider}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<IReadOnlyList<string>>.Failure($"Timeout while loading model list: {exception.Message}", "ai_timeout");
        }
        catch (HttpRequestException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI model catalog request network error. Provider={Provider}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<IReadOnlyList<string>>.Failure($"Network error while loading model list: {exception.Message}", "ai_network_error");
        }
        catch (JsonException exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI model catalog request returned invalid JSON. Provider={Provider}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<IReadOnlyList<string>>.Failure($"AI provider returned invalid JSON: {exception.Message}", "ai_models_invalid_json");
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            _logger.LogError(
                exception,
                "AI model catalog request failed unexpectedly. Provider={Provider}, BaseUrl={BaseUrl}, LatencyMs={LatencyMs}",
                request.ProviderType,
                request.BaseUrl,
                stopwatch.ElapsedMilliseconds);
            return Result<IReadOnlyList<string>>.Failure($"Model catalog loading failed: {exception.Message}", "ai_models_failed");
        }
    }

    private static Result ValidateRequest(AiProviderDiagnosticsRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BaseUrl))
        {
            return Result.Failure("AI provider base URL is not configured.", "ai_base_url_missing");
        }

        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            return Result.Failure("AI provider API key is not configured.", "ai_api_key_missing");
        }

        if (!string.Equals(request.ProviderType, "OpenAI-Compatible", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure("Only OpenAI-compatible providers are supported at this stage.", "ai_provider_not_supported");
        }

        return Result.Success();
    }

    private static string BuildModelsUri(string baseUrl)
    {
        var normalizedBaseUrl = baseUrl.TrimEnd('/');
        return normalizedBaseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
            ? $"{normalizedBaseUrl}/models"
            : $"{normalizedBaseUrl}/v1/models";
    }

    private static IReadOnlyList<string> ParseModelIds(string body)
    {
        using var document = JsonDocument.Parse(body);
        var modelIds = new List<string>();

        CollectModelIds(document.RootElement, modelIds);

        return modelIds
            .Where(modelId => !string.IsNullOrWhiteSpace(modelId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(modelId => modelId, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static void CollectModelIds(JsonElement element, ICollection<string> modelIds)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    CollectModelIds(item, modelIds);
                }

                break;

            case JsonValueKind.Object:
                if (element.TryGetProperty("data", out var dataElement))
                {
                    CollectModelIds(dataElement, modelIds);
                    return;
                }

                if (element.TryGetProperty("models", out var modelsElement))
                {
                    CollectModelIds(modelsElement, modelIds);
                    return;
                }

                if (element.TryGetProperty("id", out var idElement) &&
                    idElement.ValueKind == JsonValueKind.String &&
                    idElement.GetString() is { Length: > 0 } modelId)
                {
                    modelIds.Add(modelId);
                    return;
                }

                if (element.TryGetProperty("name", out var nameElement) &&
                    nameElement.ValueKind == JsonValueKind.String &&
                    nameElement.GetString() is { Length: > 0 } modelName)
                {
                    modelIds.Add(modelName);
                }

                break;

            case JsonValueKind.String:
                if (element.GetString() is { Length: > 0 } rawModelId)
                {
                    modelIds.Add(rawModelId);
                }

                break;
        }
    }
}
