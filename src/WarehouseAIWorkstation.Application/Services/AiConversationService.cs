using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AiConversationService : IAiConversationService
{
    private readonly ISettingsService _settingsService;
    private readonly ITokenEstimatorService _tokenEstimatorService;
    private readonly IAiChatClient _aiChatClient;
    private readonly ILogger<AiConversationService> _logger;

    public AiConversationService(
        ISettingsService settingsService,
        ITokenEstimatorService tokenEstimatorService,
        IAiChatClient aiChatClient,
        ILogger<AiConversationService> logger)
    {
        _settingsService = settingsService;
        _tokenEstimatorService = tokenEstimatorService;
        _aiChatClient = aiChatClient;
        _logger = logger;
    }

    public async Task<Result<ConversationTurnResult>> SendTurnAsync(ConversationTurnRequest request, CancellationToken ct = default)
    {
        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            return Result<ConversationTurnResult>.Failure(validation.Error!, validation.ErrorCode);
        }

        if (request.TokenEstimate.ContextWindowTokens > 0 &&
            request.TokenEstimate.LoadPercent >= 100)
        {
            return Result<ConversationTurnResult>.Failure(
                "Контекст слишком большой для текущей модели.",
                "context_too_large");
        }

        var settingsResult = await _settingsService.LoadAsync(ct);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            return Result<ConversationTurnResult>.Failure(
                settingsResult.Error ?? "Не удалось загрузить настройки AI.",
                settingsResult.ErrorCode);
        }

        var secretsResult = await _settingsService.LoadSecretsAsync(ct);
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            return Result<ConversationTurnResult>.Failure(
                secretsResult.Error ?? "Не удалось загрузить AI API key.",
                secretsResult.ErrorCode);
        }

        var settings = settingsResult.Value;
        var messages = BuildMessages(request);
        var chatRequest = new AiChatRequest
        {
            BaseUrl = settings.AiBaseUrl,
            ApiKey = secretsResult.Value.AiApiKey,
            Model = request.ModelProfile.ModelName,
            Temperature = settings.AiTemperature,
            MaxTokens = settings.AiMaxTokens,
            Messages = messages
        };

        var providerResult = await _aiChatClient.SendChatAsync(chatRequest, ct);
        if (!providerResult.IsSuccess || providerResult.Value is null)
        {
            _logger.LogWarning(
                "AI conversation request failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                request.SessionId,
                providerResult.ErrorCode,
                providerResult.Error);
            return Result<ConversationTurnResult>.Failure(
                providerResult.Error ?? "AI provider unavailable.",
                providerResult.ErrorCode);
        }

        var response = providerResult.Value;
        var assistantText = response.Choices[0].Message.Content;
        if (string.IsNullOrWhiteSpace(assistantText))
        {
            return Result<ConversationTurnResult>.Failure("AI provider вернул пустой ответ.", "ai_chat_empty_response");
        }

        var estimatedPromptTokens = response.PromptTokens ?? EstimatePromptTokens(messages, settings);
        var estimatedCompletionTokens = response.CompletionTokens ?? _tokenEstimatorService.EstimateText(
            assistantText,
            request.TokenEstimate.ContextWindowTokens > 0 ? request.TokenEstimate.ContextWindowTokens : settings.DefaultContextWindowTokens,
            settings.ContextWarningThresholdPercent,
            settings.ContextCriticalThresholdPercent).EstimatedUsedTokens;

        var finishReason = response.Choices[0].FinishReason;
        return Result<ConversationTurnResult>.Success(
            new ConversationTurnResult
            {
                IsSuccess = true,
                AssistantText = assistantText,
                PromptEstimatedTokens = estimatedPromptTokens,
                CompletionEstimatedTokens = estimatedCompletionTokens,
                ProviderMessageId = response.Id,
                FinishReason = finishReason
            });
    }

    private static Result ValidateRequest(ConversationTurnRequest request)
    {
        if (request.SessionId == Guid.Empty)
        {
            return Result.Failure("Нет активной сессии", "chat_session_missing");
        }

        if (string.IsNullOrWhiteSpace(request.UserText))
        {
            return Result.Failure("Сообщение пустое", "chat_user_text_missing");
        }

        if (string.IsNullOrWhiteSpace(request.ModelProfile.ModelName))
        {
            return Result.Failure("Не выбрана модель", "chat_model_missing");
        }

        if (string.IsNullOrWhiteSpace(request.SystemContext))
        {
            return Result.Failure("Не удалось построить system context.", "chat_system_context_missing");
        }

        if (string.IsNullOrWhiteSpace(request.RuntimeContext))
        {
            return Result.Failure("Не удалось построить runtime context.", "chat_runtime_context_missing");
        }

        return Result.Success();
    }

    private static IReadOnlyList<AiChatMessage> BuildMessages(ConversationTurnRequest request)
    {
        var messages = new List<AiChatMessage>
        {
            new()
            {
                Role = "system",
                Content = request.SystemContext
            },
            new()
            {
                Role = "system",
                Content = request.RuntimeContext
            }
        };

        if (!string.IsNullOrWhiteSpace(request.AttachmentContextBlock))
        {
            messages.Add(
                new AiChatMessage
                {
                    Role = "system",
                    Content = request.AttachmentContextBlock
                });
        }

        foreach (var historyMessage in request.History)
        {
            if (historyMessage.Role is not (ChatMessageRole.User or ChatMessageRole.Assistant))
            {
                continue;
            }

            messages.Add(
                new AiChatMessage
                {
                    Role = historyMessage.Role == ChatMessageRole.User ? "user" : "assistant",
                    Content = historyMessage.Text
                });
        }

        messages.Add(
            new AiChatMessage
            {
                Role = "user",
                Content = request.UserText
            });

        return messages;
    }

    private int EstimatePromptTokens(IReadOnlyList<AiChatMessage> messages, Domain.Settings.AppSettings settings)
    {
        var text = string.Join(Environment.NewLine + Environment.NewLine, messages.Select(message => message.Content));
        return _tokenEstimatorService.EstimateText(
            text,
            settings.DefaultContextWindowTokens,
            settings.ContextWarningThresholdPercent,
            settings.ContextCriticalThresholdPercent).EstimatedUsedTokens;
    }
}
