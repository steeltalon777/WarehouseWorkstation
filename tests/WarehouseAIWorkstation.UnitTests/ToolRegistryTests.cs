using WarehouseAIWorkstation.Application.Services;
using Xunit;

namespace WarehouseAIWorkstation.UnitTests;

public sealed class ToolRegistryTests
{
    [Fact]
    public void GetAvailableTools_ReturnsExpectedReadOnlyDirectoryTools()
    {
        var registry = new ToolRegistry();

        var tools = registry.GetAvailableTools();

        Assert.Equal(8, tools.Count);
        Assert.All(tools, tool => Assert.True(tool.ReadOnly));
        Assert.Contains(tools, tool => tool.Name == "search_items");
        Assert.Contains(tools, tool => tool.Name == "search_categories");
        Assert.Contains(tools, tool => tool.Name == "list_units");
    }
}
