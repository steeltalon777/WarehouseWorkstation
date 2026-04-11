namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Represents the current active user session.
/// </summary>
public sealed class LocalSession
{
    public Guid LocalUserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string? Role { get; set; }

    public bool IsRoot { get; set; }

    public string? SiteContextSummary { get; set; }

    public TokenStatus TokenStatus { get; set; } = TokenStatus.Unknown;

    public DateTimeOffset LoggedInAt { get; set; }

    public DateTimeOffset? AuthContextRefreshedAt { get; set; }

    public bool IsActive => !string.IsNullOrWhiteSpace(Username);

    public static LocalSession Empty() => new();

    public LocalSession Clone()
    {
        return new LocalSession
        {
            LocalUserId = LocalUserId,
            DisplayName = DisplayName,
            Username = Username,
            Role = Role,
            IsRoot = IsRoot,
            SiteContextSummary = SiteContextSummary,
            TokenStatus = TokenStatus,
            LoggedInAt = LoggedInAt,
            AuthContextRefreshedAt = AuthContextRefreshedAt
        };
    }
}
