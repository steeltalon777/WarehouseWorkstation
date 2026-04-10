using WarehouseAIWorkstation.Domain.Time;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface ITimeContextService
{
    TimeContext GetCurrent();

    TimeContext GetCurrent(string timeZoneId, string timestampFormat);

    string BuildPromptBlock();

    string BuildPromptBlock(string timeZoneId, string timestampFormat);
}
