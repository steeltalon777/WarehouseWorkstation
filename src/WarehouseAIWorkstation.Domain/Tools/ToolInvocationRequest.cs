namespace WarehouseAIWorkstation.Domain.Tools;

public sealed class ToolInvocationRequest
{
    public string ToolName { get; set; } = string.Empty;

    public Dictionary<string, object?> Arguments { get; set; } = [];

    public DateTime RequestedAt { get; set; }
}
