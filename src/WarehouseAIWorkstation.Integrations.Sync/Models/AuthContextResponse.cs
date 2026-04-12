namespace WarehouseAIWorkstation.Integrations.Sync.Models;

public sealed class AuthContextResponse
{
    public string Username { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public bool IsRoot { get; set; }

    public string? DefaultSiteId { get; set; }

    public string? DefaultSiteName { get; set; }

    public IReadOnlyList<AuthContextSiteResponse> AvailableSites { get; set; } = Array.Empty<AuthContextSiteResponse>();

    public IReadOnlyList<string> AvailableSiteNames { get; set; } = Array.Empty<string>();
}