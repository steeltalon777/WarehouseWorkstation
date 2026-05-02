using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public sealed class OpenAiCompatibleChatClient : IAiChatClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAiCompatibleChatClient> _logger;

    public OpenAiCompatibleChatClient(
        HttpClient httpClient,
        ILogger<OpenAiCompatibleChatClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<AiChatResponse>> SendChatAsync(AiChatRequest request, CancellationToken ct = default)
    {
        var validation = Validate(request);
        if (!validation.IsSuccess)
        {
            return Result<AiChatResponse>.Failure(validation.Error!, validation.ErrorCode);
        }

        try
        {
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(request.BaseUrl))
            {
                Content = new StringContent(BuildPayload(request), Encoding.UTF8, "application/json")
            };
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

            using var response = await _httpClient.SendAsync(httpRequest, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                return Result<AiChatResponse>.Failure("AI provider unauthorized (401/403). Проверьте API key.", "ai_chat_unauthorized");
            }

            if (!response.IsSuccessStatusCode)
            {
                return Result<AiChatResponse>.Failure(
                    $"AI provider returned {(int)response.StatusCode}: {body}",
                    "ai_chat_http_error");
            }

            var parsed = ParseResponse(body);
            if (parsed is null)
            {
                return Result<AiChatResponse>.Failure("AI provider вернул некорректный JSON-ответ.", "ai_chat_invalid_json");
            }

            if (parsed.Choices.Count == 0 || string.IsNullOrWhiteSpace(parsed.Choices[0].Message.Content))
            {
                return Result<AiChatResponse>.Failure("AI provider вернул пустой ответ.", "ai_chat_empty_response");
            }

            return Result<AiChatResponse>.Success(parsed);
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "AI chat timeout");
            return Result<AiChatResponse>.Failure("Таймаут при обращении к AI provider.", "ai_chat_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "AI chat network error");
            return Result<AiChatResponse>.Failure($"AI provider недоступен: {exception.Message}", "ai_chat_network_error");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "AI chat invalid JSON");
            return Result<AiChatResponse>.Failure($"Некорректный JSON в ответе AI provider: {exception.Message}", "ai_chat_invalid_json");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "AI chat request failed");
            return Result<AiChatResponse>.Failure($"Ошибка AI provider: {exception.Message}", "ai_chat_failed");
        }
    }

    public async IAsyncEnumerable<AiChatStreamChunk> SendChatStreamAsync(AiChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var validation = Validate(request);
        if (!validation.IsSuccess)
        {
            throw new InvalidOperationException($"Request validation failed: {validation.Error}");
        }

        request.Stream = true;
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildEndpoint(request.BaseUrl))
        {
            Content = new StringContent(BuildPayload(request), Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

        using var response = await _httpClient.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"AI provider returned {(int)response.StatusCode}: {errorBody}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (!line.StartsWith("data: "))
                continue;

            var data = line.Substring(6);
            if (data == "[DONE]")
                yield break;

            AiChatStreamChunk? chunk = null;
            try
            {
                chunk = ParseStreamChunk(data);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to parse SSE chunk: {Data}", data);
            }
            if (chunk != null)
                yield return chunk;
        }
    }

    private static Result Validate(AiChatRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.BaseUrl))
        {
            return Result.Failure("Не задан AI Base URL", "ai_base_url_missing");
        }

        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            return Result.Failure("Не задан AI API key", "ai_api_key_missing");
        }

        if (string.IsNullOrWhiteSpace(request.Model))
        {
            return Result.Failure("Не выбрана модель", "ai_model_missing");
        }

        if (request.Messages.Count == 0)
        {
            return Result.Failure("Пустой payload: нет сообщений.", "ai_messages_missing");
        }

        return Result.Success();
    }

    private static string BuildEndpoint(string baseUrl)
    {
        var normalized = baseUrl.TrimEnd('/');
        return normalized.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
            ? $"{normalized}/chat/completions"
            : $"{normalized}/v1/chat/completions";
    }

    private static string BuildPayload(AiChatRequest request)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = request.Model,
            ["messages"] = request.Messages.Select(message => new Dictionary<string, object?>
            {
                ["role"] = message.Role,
                ["content"] = message.Content
            }).ToArray(),
            ["temperature"] = request.Temperature,
            ["stream"] = request.Stream
        };

        if (request.MaxTokens > 0)
        {
            payload["max_tokens"] = request.MaxTokens;
        }

        return JsonSerializer.Serialize(payload);
    }

    private static AiChatResponse? ParseResponse(string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        var response = new AiChatResponse
        {
            Id = root.TryGetProperty("id", out var idElement) && idElement.ValueKind == JsonValueKind.String
                ? idElement.GetString()
                : null
        };

        if (root.TryGetProperty("choices", out var choicesElement) &&
            choicesElement.ValueKind == JsonValueKind.Array)
        {
            var choices = new List<AiChatChoice>();
            foreach (var choiceElement in choicesElement.EnumerateArray())
            {
                var content = string.Empty;
                if (choiceElement.TryGetProperty("message", out var messageElement) &&
                    messageElement.ValueKind == JsonValueKind.Object &&
                    messageElement.TryGetProperty("content", out var contentElement))
                {
                    content = contentElement.ValueKind == JsonValueKind.String
                        ? contentElement.GetString() ?? string.Empty
                        : string.Empty;
                }

                var finishReason = choiceElement.TryGetProperty("finish_reason", out var finishReasonElement) &&
                                   finishReasonElement.ValueKind == JsonValueKind.String
                    ? finishReasonElement.GetString()
                    : null;

                choices.Add(
                    new AiChatChoice
                    {
                        Message = new AiChatMessage { Role = "assistant", Content = content },
                        FinishReason = finishReason
                    });
            }

            response.Choices = choices;
        }

        if (root.TryGetProperty("usage", out var usageElement) &&
            usageElement.ValueKind == JsonValueKind.Object)
        {
            if (usageElement.TryGetProperty("prompt_tokens", out var promptElement) &&
                promptElement.ValueKind == JsonValueKind.Number &&
                promptElement.TryGetInt32(out var prompt))
            {
                response.PromptTokens = prompt;
            }

            if (usageElement.TryGetProperty("completion_tokens", out var completionElement) &&
                completionElement.ValueKind == JsonValueKind.Number &&
                completionElement.TryGetInt32(out var completion))
            {
                response.CompletionTokens = completion;
            }
        }

        return response;
    }

    private static AiChatStreamChunk? ParseStreamChunk(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var chunk = new AiChatStreamChunk
        {
            Id = root.TryGetProperty("id", out var idElement) && idElement.ValueKind == JsonValueKind.String
                ? idElement.GetString()
                : null
        };

        if (root.TryGetProperty("choices", out var choicesElement) &&
            choicesElement.ValueKind == JsonValueKind.Array &&
            choicesElement.GetArrayLength() > 0)
        {
            var choice = choicesElement[0];
            chunk.Index = choice.TryGetProperty("index", out var indexElement) && indexElement.ValueKind == JsonValueKind.Number
                ? indexElement.GetInt32()
                : 0;

            chunk.FinishReason = choice.TryGetProperty("finish_reason", out var finishElement) &&
                                 finishElement.ValueKind == JsonValueKind.String
                ? finishElement.GetString()
                : null;

            if (choice.TryGetProperty("delta", out var deltaElement) &&
                deltaElement.ValueKind == JsonValueKind.Object &&
                deltaElement.TryGetProperty("content", out var contentElement) &&
                contentElement.ValueKind == JsonValueKind.String)
            {
                chunk.Delta = contentElement.GetString();
            }
        }

        return chunk;
    }
}
