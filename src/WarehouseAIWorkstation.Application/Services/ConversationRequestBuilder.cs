using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Attachments;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class ConversationRequestBuilder : IConversationRequestBuilder
{
    private const int DefaultHistoryLimit = 20;
    private const int WarningHistoryLimit = 12;
    private const int CriticalHistoryLimit = 8;

    private readonly IChatSessionStore _chatSessionStore;
    private readonly IPromptContextBuilder _promptContextBuilder;
    private readonly IAttachmentSummaryService _attachmentSummaryService;
    private readonly IAttachmentContextBuilder _attachmentContextBuilder;
    private readonly ILogger<ConversationRequestBuilder> _logger;

    public ConversationRequestBuilder(
        IChatSessionStore chatSessionStore,
        IPromptContextBuilder promptContextBuilder,
        IAttachmentSummaryService attachmentSummaryService,
        IAttachmentContextBuilder attachmentContextBuilder,
        ILogger<ConversationRequestBuilder> logger)
    {
        _chatSessionStore = chatSessionStore;
        _promptContextBuilder = promptContextBuilder;
        _attachmentSummaryService = attachmentSummaryService;
        _attachmentContextBuilder = attachmentContextBuilder;
        _logger = logger;
    }

    public async Task<Result<ConversationTurnRequest>> BuildAsync(
        ChatSession session,
        string userText,
        ChatMode mode,
        ChatResponseStyle responseStyle,
        ModelProfile modelProfile,
        TimeContext timeContext,
        TokenEstimate tokenEstimate,
        CancellationToken ct = default)
    {
        if (session.Id == Guid.Empty)
        {
            return Result<ConversationTurnRequest>.Failure("Нет активной сессии", "chat_session_missing");
        }

        if (string.IsNullOrWhiteSpace(userText))
        {
            return Result<ConversationTurnRequest>.Failure("Сообщение пустое", "chat_user_text_missing");
        }

        var allMessages = await _chatSessionStore.GetMessagesAsync(session.Id, ct);
        var historyLimit = ResolveHistoryLimit(tokenEstimate);
        var history = allMessages
            .Where(message => message.Role is ChatMessageRole.User or ChatMessageRole.Assistant)
            .OrderByDescending(message => message.CreatedAt)
            .Take(historyLimit)
            .OrderBy(message => message.CreatedAt)
            .ToArray();

        var systemContext = _promptContextBuilder.BuildSystemContext(mode, responseStyle, modelProfile, timeContext);
        var runtimeContext = _promptContextBuilder.BuildRuntimeContext(session, modelProfile, timeContext, tokenEstimate);
        var sessionAttachments = await _chatSessionStore.GetAttachmentsAsync(session.Id, ct);
        var finalAttachments = sessionAttachments
            .Where(a => a.ProcessingStatus is AttachmentProcessingStatus.Classified
                or AttachmentProcessingStatus.ReadyForProcessing
                or AttachmentProcessingStatus.Unsupported
                or AttachmentProcessingStatus.Failed)
            .ToArray();
        var skippedCount = sessionAttachments.Count - finalAttachments.Length;
        var attachmentSummaries = _attachmentSummaryService.BuildSummaries(finalAttachments);
        var attachmentContextBlock = _attachmentContextBuilder.BuildContextBlock(attachmentSummaries);

        _logger.LogInformation(
            "Conversation turn request built. SessionId={SessionId}, HistoryCount={HistoryCount}, AttachmentCount={AttachmentCount}, SkippedAttachments={SkippedAttachments}, HistoryLimit={HistoryLimit}, ContextLoadPercent={ContextLoadPercent}",
            session.Id,
            history.Length,
            finalAttachments.Length,
            skippedCount,
            historyLimit,
            tokenEstimate.LoadPercent);

        return Result<ConversationTurnRequest>.Success(
            new ConversationTurnRequest
            {
                SessionId = session.Id,
                UserText = userText.Trim(),
                Mode = mode,
                ResponseStyle = responseStyle,
                ModelProfile = modelProfile,
                TimeContext = timeContext,
                TokenEstimate = tokenEstimate,
                SystemContext = systemContext,
                RuntimeContext = runtimeContext,
                AttachmentContextBlock = attachmentContextBlock,
                History = history
            });
    }

    private static int ResolveHistoryLimit(TokenEstimate tokenEstimate)
    {
        if (tokenEstimate.IsCritical)
        {
            return CriticalHistoryLimit;
        }

        if (tokenEstimate.IsWarning)
        {
            return WarningHistoryLimit;
        }

        return DefaultHistoryLimit;
    }
}
