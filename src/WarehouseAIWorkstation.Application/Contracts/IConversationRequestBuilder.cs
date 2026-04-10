using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IConversationRequestBuilder
{
    Task<Result<ConversationTurnRequest>> BuildAsync(
        ChatSession session,
        string userText,
        ChatMode mode,
        ChatResponseStyle responseStyle,
        ModelProfile modelProfile,
        TimeContext timeContext,
        TokenEstimate tokenEstimate,
        CancellationToken ct = default);
}
