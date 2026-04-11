using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Refreshes auth context from SyncServer and updates user binding.
/// </summary>
public interface IAuthContextRefreshService
{
    Task<AuthContextRefreshResult> RefreshAsync(
        string baseUrl,
        string syncToken,
        CancellationToken ct = default);
}

public sealed class AuthContextRefreshResult
{
    public bool IsSuccess { get; init; }

    public string? Error { get; init; }

    public string? ErrorCode { get; init; }

    public string? Username { get; init; }

    public string? Role { get; init; }

    public bool IsRoot { get; init; }

    public string? DefaultSite { get; init; }

    public IReadOnlyList<string> AvailableSites { get; init; } = Array.Empty<string>();

    public TokenStatus TokenStatus { get; init; } = TokenStatus.Unknown;

    public static AuthContextRefreshResult Success(
        string username,
        string role,
        bool isRoot,
        string? defaultSite,
        IReadOnlyList<string> availableSites)
        => new()
        {
            IsSuccess = true,
            Username = username,
            Role = role,
            IsRoot = isRoot,
            DefaultSite = defaultSite,
            AvailableSites = availableSites,
            TokenStatus = TokenStatus.Valid
        };

    public static AuthContextRefreshResult Failure(
        string error,
        string errorCode = "auth_context_refresh_failed",
        TokenStatus tokenStatus = TokenStatus.Error)
        => new() { IsSuccess = false, Error = error, ErrorCode = errorCode, TokenStatus = tokenStatus };
}
