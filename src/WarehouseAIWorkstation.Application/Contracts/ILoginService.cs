using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Contracts;

/// <summary>
/// Orchestrates the local login flow.
/// </summary>
public interface ILoginService
{
    /// <summary>
    /// Attempts to login with the given user and optional password.
    /// Returns success only if password verification (if any) and auth context refresh both succeed.
    /// </summary>
    Task<LoginResult> LoginAsync(
        Guid userId,
        string? password,
        CancellationToken ct = default);

    /// <summary>
    /// Attempts to login with local username and password.
    /// </summary>
    Task<LoginResult> LoginByUsernameAsync(
        string username,
        string password,
        CancellationToken ct = default);
}

public sealed class LoginResult
{
    public bool IsSuccess { get; init; }

    public string? Error { get; init; }

    public string? ErrorCode { get; init; }

    public LocalSession? Session { get; init; }

    public static LoginResult Success(LocalSession session) => new() { IsSuccess = true, Session = session };

    public static LoginResult Failure(string error, string errorCode = "login_failed") =>
        new() { IsSuccess = false, Error = error, ErrorCode = errorCode };
}
