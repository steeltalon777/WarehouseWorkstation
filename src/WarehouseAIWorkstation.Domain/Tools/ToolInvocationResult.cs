namespace WarehouseAIWorkstation.Domain.Tools;

public sealed class ToolInvocationResult
{
    public string ToolName { get; set; } = string.Empty;

    public ToolInvocationStatus Status { get; set; }

    public string Summary { get; set; } = string.Empty;

    public object? Data { get; set; }

    public string? ErrorMessage { get; set; }

    public string? SourceEndpoint { get; set; }

    public long LatencyMs { get; set; }
}
