namespace WarehouseAIWorkstation.Domain.AI;

public sealed class TokenEstimate
{
    public int EstimatedUsedTokens { get; set; }

    public int ContextWindowTokens { get; set; }

    public double LoadPercent { get; set; }

    public bool IsWarning { get; set; }

    public bool IsCritical { get; set; }

    public string DisplayText { get; set; } = string.Empty;

    public string HealthLabel { get; set; } = string.Empty;
}
