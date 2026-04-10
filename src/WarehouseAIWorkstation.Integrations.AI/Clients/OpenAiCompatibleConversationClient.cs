using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public sealed class OpenAiCompatibleConversationClient : IAiConversationClient
{
    private static readonly Regex MaxTokensRangeRegex = new(
        @"valid range of max_tokens is \[1,\s*(\d+)\]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenAiCompatibleConversationClient> _logger;

    public OpenAiCompatibleConversationClient(
        HttpClient httpClient,
        ILogger<OpenAiCompatibleConversationClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<Result<AiConversationResponse>> CompleteAsync(AiConversationRequest request, CancellationToken ct = default)
    {
        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            _logger.LogWarning("AI provider request validation failed: {Error}", validation.Error);
            return Result<AiConversationResponse>.Failure(validation.Error!, validation.ErrorCode);
        }

        _logger.LogInformation(
            "AI provider request prepared. Provider={ProviderType}, BaseUrl={BaseUrl}, Model={Model}, MessageCount={MessageCount}, Temperature={Temperature}, MaxTokens={MaxTokens}",
            request.ProviderType,
            request.BaseUrl,
            request.Model,
            request.Messages.Count,
            request.Temperature,
            request.MaxTokens);

        _logger.LogDebug(
            "AI provider request preview. SystemPreview={SystemPreview}, UserPreview={UserPreview}",
            BuildMessagePreview(request.Messages, "system", 400),
            BuildLastMessagePreview(request.Messages, "user", 500));

        try
        {
            var responsePayload = await SendRequestAsync(request, request.MaxTokens, ct);
            if (!responsePayload.IsSuccessStatusCode &&
                request.MaxTokens > 0 &&
                TryGetRetryMaxTokens(responsePayload.StatusCode, responsePayload.Body, request.MaxTokens, out var retryMaxTokens))
            {
                _logger.LogWarning(
                    "AI provider rejected max_tokens={RequestedMaxTokens}. Retrying with max_tokens={RetryMaxTokens}",
                    request.MaxTokens,
                    retryMaxTokens);

                responsePayload = await SendRequestAsync(request, retryMaxTokens, ct);
            }

            if (!responsePayload.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AI provider returned non-success status. StatusCode={StatusCode}, LatencyMs={LatencyMs}, ErrorPreview={ErrorPreview}",
                    (int)responsePayload.StatusCode,
                    responsePayload.LatencyMs,
                    LogSanitizer.Preview(responsePayload.Body, 1000));

                return Result<AiConversationResponse>.Failure(
                    $"AI provider returned {(int)responsePayload.StatusCode}: {responsePayload.Body}",
                    "ai_chat_http_error");
            }

            var parsed = ParseResponse(responsePayload.Body);
            if (string.IsNullOrWhiteSpace(parsed.AssistantText))
            {
                _logger.LogWarning(
                    "AI provider returned empty assistant response. StatusCode={StatusCode}, LatencyMs={LatencyMs}, BodyPreview={BodyPreview}",
                    (int)responsePayload.StatusCode,
                    responsePayload.LatencyMs,
                    LogSanitizer.Preview(responsePayload.Body, 1000));

                return Result<AiConversationResponse>.Failure("AI provider returned an empty assistant response.", "ai_chat_empty_response");
            }

            parsed.RawBody = responsePayload.Body;
            parsed.LatencyMs = responsePayload.LatencyMs;

            _logger.LogInformation(
                "AI provider response received. StatusCode={StatusCode}, LatencyMs={LatencyMs}, FinishReason={FinishReason}, PromptTokens={PromptTokens}, CompletionTokens={CompletionTokens}, ProviderMessageId={ProviderMessageId}",
                (int)responsePayload.StatusCode,
                parsed.LatencyMs,
                parsed.FinishReason,
                parsed.PromptTokens,
                parsed.CompletionTokens,
                parsed.ProviderMessageId);

            _logger.LogDebug("AI provider response preview: {ResponsePreview}", LogSanitizer.Preview(parsed.AssistantText, 1000));

            return Result<AiConversationResponse>.Success(parsed);
        }
        catch (TaskCanceledException exception)
        {
            _logger.LogError(exception, "Timeout while calling AI provider");
            return Result<AiConversationResponse>.Failure($"Timeout while calling AI provider: {exception.Message}", "ai_chat_timeout");
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "Network error while calling AI provider");
            return Result<AiConversationResponse>.Failure($"Network error while calling AI provider: {exception.Message}", "ai_chat_network_error");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "AI provider returned invalid JSON");
            return Result<AiConversationResponse>.Failure($"AI provider returned invalid JSON: {exception.Message}", "ai_chat_invalid_json");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "AI conversation failed unexpectedly");
            return Result<AiConversationResponse>.Failure($"AI conversation failed: {exception.Message}", "ai_chat_failed");
        }
    }

    private static Result ValidateRequest(AiConversationRequest request)
    {
        if (!string.Equals(request.ProviderType, "OpenAI-Compatible", StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure("Only OpenAI-compatible providers are supported at this stage.", "ai_provider_not_supported");
        }

        if (string.IsNullOrWhiteSpace(request.BaseUrl))
        {
            return Result.Failure("AI provider base URL is not configured.", "ai_base_url_missing");
        }

        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            return Result.Failure("AI provider API key is not configured.", "ai_api_key_missing");
        }

        if (string.IsNullOrWhiteSpace(request.Model))
        {
            return Result.Failure("AI model is not configured.", "ai_model_missing");
        }

        if (request.Messages.Count == 0)
        {
            return Result.Failure("Conversation request does not contain any messages.", "ai_messages_missing");
        }

        return Result.Success();
    }

    private async Task<ResponsePayload> SendRequestAsync(AiConversationRequest request, int maxTokens, CancellationToken ct)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, BuildChatCompletionsUri(request.BaseUrl))
        {
            Content = new StringContent(BuildRequestBody(request, maxTokens), Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

        var stopwatch = Stopwatch.StartNew();
        using var response = await _httpClient.SendAsync(httpRequest, ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        stopwatch.Stop();

        return new ResponsePayload(response.IsSuccessStatusCode, response.StatusCode, body, stopwatch.ElapsedMilliseconds);
    }

    private static string BuildChatCompletionsUri(string baseUrl)
    {
        var normalizedBaseUrl = baseUrl.TrimEnd('/');
        return normalizedBaseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
            ? $"{normalizedBaseUrl}/chat/completions"
            : $"{normalizedBaseUrl}/chat/completions";
    }

    private static string BuildRequestBody(AiConversationRequest request, int maxTokens)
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
            ["stream"] = false
        };

        if (maxTokens > 0)
        {
            payload["max_tokens"] = maxTokens;
        }

        return JsonSerializer.Serialize(payload);
    }

    private static bool TryGetRetryMaxTokens(HttpStatusCode statusCode, string body, int requestedMaxTokens, out int retryMaxTokens)
    {
        retryMaxTokens = 0;
        if (statusCode != HttpStatusCode.BadRequest || string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var match = MaxTokensRangeRegex.Match(body);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out var providerMaxTokens))
        {
            return false;
        }

        retryMaxTokens = Math.Min(requestedMaxTokens, providerMaxTokens);
        return retryMaxTokens > 0 && retryMaxTokens != requestedMaxTokens;
    }

    private static AiConversationResponse ParseResponse(string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        var assistantText = ExtractAssistantText(root);
        var promptTokens = ExtractUsageToken(root, "prompt_tokens");
        var completionTokens = ExtractUsageToken(root, "completion_tokens");
        var finishReason = ExtractFinishReason(root);
        var providerMessageId = root.TryGetProperty("id", out var idElement) && idElement.ValueKind == JsonValueKind.String
            ? idElement.GetString()
            : null;

        return new AiConversationResponse
        {
            AssistantText = assistantText,
            PromptTokens = promptTokens,
            CompletionTokens = completionTokens,
            FinishReason = finishReason,
            ProviderMessageId = providerMessageId
        };
    }

    private static string ExtractAssistantText(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choicesElement) ||
            choicesElement.ValueKind != JsonValueKind.Array ||
            choicesElement.GetArrayLength() == 0)
        {
            return string.Empty;
        }

        var choiceElement = choicesElement[0];
        if (!choiceElement.TryGetProperty("message", out var messageElement) ||
            messageElement.ValueKind != JsonValueKind.Object)
        {
            return string.Empty;
        }

        var content = ExtractContent(messageElement);
        if (!string.IsNullOrWhiteSpace(content))
        {
            return content;
        }

        if (messageElement.TryGetProperty("reasoning_content", out var reasoningElement) &&
            reasoningElement.ValueKind == JsonValueKind.String)
        {
            return reasoningElement.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    private static string ExtractContent(JsonElement messageElement)
    {
        if (!messageElement.TryGetProperty("content", out var contentElement))
        {
            return string.Empty;
        }

        return contentElement.ValueKind switch
        {
            JsonValueKind.String => contentElement.GetString() ?? string.Empty,
            JsonValueKind.Array => string.Join(
                Environment.NewLine,
                contentElement.EnumerateArray()
                    .Select(ExtractContentPart)
                    .Where(part => !string.IsNullOrWhiteSpace(part))),
            _ => string.Empty
        };
    }

    private static string ExtractContentPart(JsonElement partElement)
    {
        if (partElement.ValueKind == JsonValueKind.String)
        {
            return partElement.GetString() ?? string.Empty;
        }

        if (partElement.ValueKind != JsonValueKind.Object)
        {
            return string.Empty;
        }

        if (partElement.TryGetProperty("text", out var textElement) &&
            textElement.ValueKind == JsonValueKind.String)
        {
            return textElement.GetString() ?? string.Empty;
        }

        if (partElement.TryGetProperty("content", out var contentElement) &&
            contentElement.ValueKind == JsonValueKind.String)
        {
            return contentElement.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    private static int? ExtractUsageToken(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty("usage", out var usageElement) ||
            usageElement.ValueKind != JsonValueKind.Object ||
            !usageElement.TryGetProperty(propertyName, out var tokenElement))
        {
            return null;
        }

        return tokenElement.ValueKind == JsonValueKind.Number && tokenElement.TryGetInt32(out var value)
            ? value
            : null;
    }

    private static string? ExtractFinishReason(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choicesElement) ||
            choicesElement.ValueKind != JsonValueKind.Array ||
            choicesElement.GetArrayLength() == 0)
        {
            return null;
        }

        var choiceElement = choicesElement[0];
        return choiceElement.TryGetProperty("finish_reason", out var finishReasonElement) &&
               finishReasonElement.ValueKind == JsonValueKind.String
            ? finishReasonElement.GetString()
            : null;
    }

    private static string BuildMessagePreview(IReadOnlyList<AiConversationMessage> messages, string role, int maxLength)
    {
        var matching = messages.Where(message => string.Equals(message.Role, role, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matching.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(" | ", matching.Select(message => LogSanitizer.Preview(message.Content, maxLength)));
    }

    private static string BuildLastMessagePreview(IReadOnlyList<AiConversationMessage> messages, string role, int maxLength)
    {
        var message = messages.LastOrDefault(item => string.Equals(item.Role, role, StringComparison.OrdinalIgnoreCase));
        return message is null ? string.Empty : LogSanitizer.Preview(message.Content, maxLength);
    }

    private sealed record ResponsePayload(
        bool IsSuccessStatusCode,
        HttpStatusCode StatusCode,
        string Body,
        long LatencyMs);
}
