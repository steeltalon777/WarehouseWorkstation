using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Chat;
using WarehouseAIWorkstation.Domain.Time;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IPromptContextBuilder
{
    string BuildSystemContext(ChatMode mode, ChatResponseStyle responseStyle, ModelProfile profile, TimeContext timeContext);

    string BuildRuntimeContext(ChatSession session, ModelProfile profile, TimeContext timeContext, TokenEstimate tokenEstimate);
}
