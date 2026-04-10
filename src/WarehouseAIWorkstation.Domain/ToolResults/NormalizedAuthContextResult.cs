namespace WarehouseAIWorkstation.Domain.ToolResults;

public sealed class NormalizedAuthContextResult
{
    public string Username { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public bool IsRoot { get; set; }

    public string? DefaultSiteName { get; set; }

    public IReadOnlyList<string> AvailableSiteNames { get; set; } = Array.Empty<string>();
}
