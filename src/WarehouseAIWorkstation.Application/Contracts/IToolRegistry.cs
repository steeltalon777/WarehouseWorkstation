using WarehouseAIWorkstation.Domain.Tools;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IToolRegistry
{
    IReadOnlyList<ToolDefinition> GetAvailableTools();

    ToolDefinition? GetByName(string name);
}
