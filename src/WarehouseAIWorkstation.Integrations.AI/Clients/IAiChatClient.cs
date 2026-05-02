using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public interface IAiChatClient
{
    Task<Result<AiChatResponse>> SendChatAsync(AiChatRequest request, CancellationToken ct = default);

    IAsyncEnumerable<AiChatStreamChunk> SendChatStreamAsync(AiChatRequest request, CancellationToken ct = default);
}
