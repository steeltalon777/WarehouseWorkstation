namespace WarehouseAIWorkstation.Domain.AI;

public sealed class ModelCapabilities
{
    public bool SupportsVision { get; set; }

    public bool SupportsToolCalling { get; set; }

    public bool SupportsLargeContext { get; set; }

    public bool SupportsSystemPrompt { get; set; }

    public bool SupportsImages { get; set; }

    public bool SupportsFileContext { get; set; }
}
