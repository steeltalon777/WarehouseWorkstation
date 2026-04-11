namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Binds a local user to their server-side sync identity.
/// </summary>
public sealed class LocalUserBinding
{
    public Guid LocalUserId { get; set; }

    /// <summary>
    /// Encrypted sync token — never stored in plain text.
    /// </summary>
    public string EncryptedSyncToken { get; set; } = string.Empty;

    public TokenStatus TokenStatus { get; set; } = TokenStatus.Unknown;

    /// <summary>
    /// Last confirmed role from auth context.
    /// </summary>
    public string? CachedRole { get; set; }

    public bool CachedIsRoot { get; set; }

    public string? CachedDefaultSite { get; set; }

    public string? CachedAvailableSitesSummary { get; set; }

    public DateTimeOffset? LastAuthContextAt { get; set; }

    public LocalUserBinding Clone()
    {
        return new LocalUserBinding
        {
            LocalUserId = LocalUserId,
            EncryptedSyncToken = EncryptedSyncToken,
            TokenStatus = TokenStatus,
            CachedRole = CachedRole,
            CachedIsRoot = CachedIsRoot,
            CachedDefaultSite = CachedDefaultSite,
            CachedAvailableSitesSummary = CachedAvailableSitesSummary,
            LastAuthContextAt = LastAuthContextAt
        };
    }
}
