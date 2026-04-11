namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Represents a local user profile on this workstation.
/// </summary>
public sealed class LocalUser
{
    public Guid LocalUserId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Server-side identity key (username or similar).
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Display name shown in UI.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public bool HasLocalPassword { get; set; }

    public DateTimeOffset? LastLoginAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public LocalUser Clone()
    {
        return new LocalUser
        {
            LocalUserId = LocalUserId,
            Username = Username,
            DisplayName = DisplayName,
            IsActive = IsActive,
            HasLocalPassword = HasLocalPassword,
            LastLoginAt = LastLoginAt,
            CreatedAt = CreatedAt,
            UpdatedAt = UpdatedAt
        };
    }
}
