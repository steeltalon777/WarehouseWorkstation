using Microsoft.Extensions.Logging;
using System.Text;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

/// <summary>
/// AI conversation service with execution budget tracking.
/// Stage 6 — FR-12, FR-16: integrates execution budget into conversation flow.
/// </summary>
public sealed class AiConversationService : IAiConversationService
{
    private readonly ISettingsService _settingsService;
    private readonly ITokenEstimatorService _tokenEstimatorService;
    private readonly IAiChatClient _aiChatClient;
    private readonly IAiExecutionControlService? _executionControlService;
    private readonly IAiToolLogService? _toolLogService;
    private readonly ILogger<AiConversationService> _logger;

    public AiConversationService(
        ISettingsService settingsService,
        ITokenEstimatorService tokenEstimatorService,
        IAiChatClient aiChatClient,
        ILogger<AiConversationService> logger,
        IAiExecutionControlService? executionControlService = null,
        IAiToolLogService? toolLogService = null)
    {
        _settingsService = settingsService;
        _tokenEstimatorService = tokenEstimatorService;
        _aiChatClient = aiChatClient;
        _executionControlService = executionControlService;
        _toolLogService = toolLogService;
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

        // Stage 6: Check execution budget if we have an active execution session
        if (_executionControlService is not null)
        {
            var activeSessionResult = await _executionControlService.GetActiveSessionAsync(request.SessionId, ct);
            if (activeSessionResult.IsSuccess && activeSessionResult.Value is not null)
            {
                var activeSession = activeSessionResult.Value;

                // Check if budget is exhausted
                var budgetExhaustedResult = await _executionControlService.IsBudgetExhaustedAsync(activeSession.Id, ct);
                if (budgetExhaustedResult.IsSuccess && budgetExhaustedResult.Value)
                {
                    _logger.LogWarning(
                        "Execution session budget exhausted. SessionId={SessionId}, Budget={Budget}",
                        activeSession.Id, activeSession.GetBudgetSummary());
                    return Result<ConversationTurnResult>.Failure(
                        $"Execution budget exhausted. {activeSession.GetBudgetSummary()}",
                        "execution_budget_exhausted");
                }
            }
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
            Stream = false,
            Messages = messages
        };

        // Stage 6: Record tool call start in tool log if execution session is active
        var toolLogEntry = new AiToolLogEntry
        {
            SessionId = request.SessionId,
            StepNumber = 0, // Will be updated by execution control
            ToolName = "ai_chat",
            ToolIntent = $"AI conversation turn. Mode: {request.Mode}",
            InputSummary = $"User message ({request.UserText.Length} chars)",
            StartTime = DateTime.UtcNow
        };

        var providerResult = await _aiChatClient.SendChatAsync(chatRequest, ct);

        // Stage 6: Record tool call result
        toolLogEntry.EndTime = DateTime.UtcNow;
        if (providerResult.IsSuccess && providerResult.Value is not null)
        {
            toolLogEntry.Status = "success";
            toolLogEntry.ResultSummary = $"AI response ({providerResult.Value.Choices[0].Message.Content.Length} chars)";
        }
        else
        {
            toolLogEntry.Status = "failed";
            toolLogEntry.ErrorText = providerResult.Error;
            toolLogEntry.ResultSummary = "AI provider failed or returned empty response";
        }

        if (_toolLogService is not null)
        {
            await _toolLogService.RecordAsync(toolLogEntry, ct);
        }

        if (!providerResult.IsSuccess || providerResult.Value is null)
        {
            _logger.LogWarning(
                "AI conversation request failed. SessionId={SessionId}, ErrorCode={ErrorCode}, Error={Error}",
                request.SessionId,
                providerResult.ErrorCode,
                providerResult.Error);

            // Stage 6: Record step failure in execution budget
            if (_executionControlService is not null)
            {
                var activeSessionResult = await _executionControlService.GetActiveSessionAsync(request.SessionId, ct);
                if (activeSessionResult.IsSuccess && activeSessionResult.Value is not null)
                {
                    await _executionControlService.RecordStepAsync(activeSessionResult.Value.Id, 0, ct);
                }
            }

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

        var totalTokensUsed = estimatedPromptTokens + estimatedCompletionTokens;

        // Stage 6: Record successful step in execution budget
        if (_executionControlService is not null)
        {
            var activeSessionResult = await _executionControlService.GetActiveSessionAsync(request.SessionId, ct);
            if (activeSessionResult.IsSuccess && activeSessionResult.Value is not null)
            {
                await _executionControlService.RecordStepAsync(activeSessionResult.Value.Id, totalTokensUsed, ct);
            }
        }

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

    public async IAsyncEnumerable<ConversationStreamChunk> SendTurnStreamAsync(ConversationTurnRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var validation = ValidateRequest(request);
        if (!validation.IsSuccess)
        {
            throw new InvalidOperationException($"Request validation failed: {validation.Error}");
        }

        if (request.TokenEstimate.ContextWindowTokens > 0 &&
            request.TokenEstimate.LoadPercent >= 100)
        {
            throw new InvalidOperationException("Контекст слишком большой для текущей модели.");
        }

        // Stage 6: Check execution budget if we have an active execution session
        if (_executionControlService is not null)
        {
            var activeSessionResult = await _executionControlService.GetActiveSessionAsync(request.SessionId, ct);
            if (activeSessionResult.IsSuccess && activeSessionResult.Value is not null)
            {
                var activeSession = activeSessionResult.Value;
                var budgetExhaustedResult = await _executionControlService.IsBudgetExhaustedAsync(activeSession.Id, ct);
                if (budgetExhaustedResult.IsSuccess && budgetExhaustedResult.Value)
                {
                    throw new InvalidOperationException($"Execution budget exhausted. {activeSession.GetBudgetSummary()}");
                }
            }
        }

        var settingsResult = await _settingsService.LoadAsync(ct);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            throw new InvalidOperationException(settingsResult.Error ?? "Не удалось загрузить настройки AI.");
        }

        var secretsResult = await _settingsService.LoadSecretsAsync(ct);
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            throw new InvalidOperationException(secretsResult.Error ?? "Не удалось загрузить AI API key.");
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
            Stream = true,
            Messages = messages
        };

        // Stage 6: Record tool call start
        var toolLogEntry = new AiToolLogEntry
        {
            SessionId = request.SessionId,
            StepNumber = 0,
            ToolName = "ai_chat_stream",
            ToolIntent = $"AI streaming conversation turn. Mode: {request.Mode}",
            InputSummary = $"User message ({request.UserText.Length} chars)",
            StartTime = DateTime.UtcNow
        };

        var accumulatedText = new StringBuilder();
        var accumulatedTokens = 0;

        // Используем отдельную переменную для отслеживания исключений
        Exception? streamingException = null;
        
        // Оборачиваем поток в блок try-catch, но без yield внутри
        var streamEnumerator = _aiChatClient.SendChatStreamAsync(chatRequest, ct).WithCancellation(ct).GetAsyncEnumerator();
        
        try
        {
            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = await streamEnumerator.MoveNextAsync();
                }
                catch (Exception ex)
                {
                    streamingException = ex;
                    throw;
                }
                
                if (!hasNext)
                {
                    break;
                }
                
                var chunk = streamEnumerator.Current;
                
                if (!string.IsNullOrEmpty(chunk.Delta))
                {
                    accumulatedText.Append(chunk.Delta);
                    accumulatedTokens += _tokenEstimatorService.EstimateText(
                        chunk.Delta,
                        request.TokenEstimate.ContextWindowTokens > 0 ? request.TokenEstimate.ContextWindowTokens : settings.DefaultContextWindowTokens,
                        settings.ContextWarningThresholdPercent,
                        settings.ContextCriticalThresholdPercent).EstimatedUsedTokens;
                }

                yield return new ConversationStreamChunk
                {
                    Delta = chunk.Delta,
                    IsFinished = chunk.IsFinished,
                    FinishReason = chunk.FinishReason,
                    ProviderMessageId = chunk.Id,
                    EstimatedTokens = accumulatedTokens
                };

                if (chunk.IsFinished)
                {
                    break;
                }
            }
        }
        finally
        {
            await streamEnumerator.DisposeAsync();
            
            // Stage 6: Record streaming completion (success or failure)
            toolLogEntry.EndTime = DateTime.UtcNow;
            
            if (streamingException is null)
            {
                toolLogEntry.Status = "success";
                toolLogEntry.ResultSummary = $"AI streaming response ({accumulatedText.Length} chars, ~{accumulatedTokens} tokens)";

                if (_executionControlService is not null)
                {
                    var activeSessionResult = await _executionControlService.GetActiveSessionAsync(request.SessionId, ct);
                    if (activeSessionResult.IsSuccess && activeSessionResult.Value is not null)
                    {
                        await _executionControlService.RecordStepAsync(activeSessionResult.Value.Id, accumulatedTokens, ct);
                    }
                }
            }
            else
            {
                toolLogEntry.Status = "failed";
                toolLogEntry.ErrorText = streamingException.Message;
                toolLogEntry.ResultSummary = "AI streaming failed";
            }
            
            if (_toolLogService is not null)
            {
                await _toolLogService.RecordAsync(toolLogEntry, ct);
            }
        }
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
