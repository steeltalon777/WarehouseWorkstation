using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface ITokenEstimatorService
{
    TokenEstimate EstimateText(string text, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent);

    TokenEstimate EstimateMessages(IEnumerable<ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent);

    TokenEstimate EstimateSession(ChatSession session, IEnumerable<ChatMessage> messages, int contextWindowTokens, int warningThresholdPercent, int criticalThresholdPercent);
}
