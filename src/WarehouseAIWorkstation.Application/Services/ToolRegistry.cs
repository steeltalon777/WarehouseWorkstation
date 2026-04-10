using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Tools;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class ToolRegistry : IToolRegistry
{
    private readonly IReadOnlyList<ToolDefinition> _tools =
    [
        new()
        {
            Name = "get_auth_context",
            Description = "Get AI user context, role, and available sites.",
            Category = "directory",
            ReadOnly = true,
            InputFields = Array.Empty<string>()
        },
        new()
        {
            Name = "search_items",
            Description = "Search catalog items by text, category, and site.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["search", "category_id", "page", "page_size", "site_id"]
        },
        new()
        {
            Name = "search_categories",
            Description = "Search categories by text, parent, and site.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["search", "parent_id", "page", "page_size", "site_id"]
        },
        new()
        {
            Name = "get_category_items",
            Description = "List items inside a category.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["category_id", "search", "page", "page_size", "site_id"]
        },
        new()
        {
            Name = "get_category_children",
            Description = "List child categories.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["category_id", "page", "page_size", "site_id"]
        },
        new()
        {
            Name = "get_category_parent_chain",
            Description = "Get category parent chain.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["category_id", "site_id"]
        },
        new()
        {
            Name = "list_units",
            Description = "List units of measure.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["updated_after", "limit", "site_id"]
        },
        new()
        {
            Name = "list_sites",
            Description = "List sites.",
            Category = "directory",
            ReadOnly = true,
            InputFields = ["is_active"]
        }
    ];

    public IReadOnlyList<ToolDefinition> GetAvailableTools() => _tools;

    public ToolDefinition? GetByName(string name) =>
        _tools.FirstOrDefault(tool => string.Equals(tool.Name, name, StringComparison.OrdinalIgnoreCase));
}
