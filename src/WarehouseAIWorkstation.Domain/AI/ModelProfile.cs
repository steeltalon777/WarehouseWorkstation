namespace WarehouseAIWorkstation.Domain.AI;

public sealed class ModelProfile
{
    public string ProfileName { get; set; } = string.Empty;

    public string ProviderType { get; set; } = string.Empty;

    public string ModelName { get; set; } = string.Empty;

    public ModelCapabilities Capabilities { get; set; } = new();

    public int MaxContextTokens { get; set; }

    public bool RecommendedForDocumentAnalysis { get; set; }

    public bool RecommendedForHeavyReasoning { get; set; }
}
