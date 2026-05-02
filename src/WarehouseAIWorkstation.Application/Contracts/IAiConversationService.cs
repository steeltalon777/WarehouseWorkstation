using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IAiConversationService
{
    Task<Result<ConversationTurnResult>> SendTurnAsync(ConversationTurnRequest request, CancellationToken ct = default);

    IAsyncEnumerable<ConversationStreamChunk> SendTurnStreamAsync(ConversationTurnRequest request, CancellationToken ct = default);
}
