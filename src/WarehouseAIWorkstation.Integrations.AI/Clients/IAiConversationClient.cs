using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.AI.Clients;

public interface IAiConversationClient
{
    Task<Result<AiConversationResponse>> CompleteAsync(AiConversationRequest request, CancellationToken ct = default);
}
