using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Users;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class AuthContextRefreshService : IAuthContextRefreshService
{
    private readonly IAuthContextClient _authContextClient;
    private readonly ILogger<AuthContextRefreshService> _logger;

    public AuthContextRefreshService(
        IAuthContextClient authContextClient,
        ILogger<AuthContextRefreshService> logger)
    {
        _authContextClient = authContextClient;
        _logger = logger;
    }

    public async Task<AuthContextRefreshResult> RefreshAsync(
        string baseUrl,
        string syncToken,
        CancellationToken ct = default)
    {
        try
        {
            var result = await _authContextClient.GetAuthContextAsync(baseUrl, syncToken, ct);
            if (!result.IsSuccess || result.Value is null)
            {
                var error = result.Error ?? "Auth context returned no data.";
                _logger.LogWarning("Auth context refresh failed: {Error}", error);

                var tokenStatus = DetermineTokenStatus(result.ErrorCode);
                return AuthContextRefreshResult.Failure(
                    error,
                    result.ErrorCode ?? "auth_context_no_data",
                    tokenStatus);
            }

            var response = result.Value;
            var username = response.Username ?? string.Empty;
            var role = response.Role ?? string.Empty;
            var isRoot = response.IsRoot;
            var defaultSite = response.DefaultSiteName;
            var availableSites = response.AvailableSiteNames ?? Array.Empty<string>();

            _logger.LogInformation(
                "Auth context refreshed: Username={Username}, Role={Role}, IsRoot={IsRoot}, DefaultSite={DefaultSite}",
                username,
                role,
                isRoot,
                defaultSite);

            return AuthContextRefreshResult.Success(
                username,
                role,
                isRoot,
                defaultSite,
                availableSites);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auth context refresh threw an exception.");
            return AuthContextRefreshResult.Failure(
                $"Ошибка проверки сервера: {ex.Message}",
                "auth_context_exception",
                TokenStatus.Error);
        }
    }

    private static TokenStatus DetermineTokenStatus(string? errorCode)
    {
        if (string.IsNullOrWhiteSpace(errorCode))
        {
            return TokenStatus.Error;
        }

        var lower = errorCode.ToLowerInvariant();
        if (lower.Contains("unauthorized") || lower.Contains("forbidden") || lower.Contains("denied"))
        {
            return TokenStatus.Denied;
        }

        if (lower.Contains("invalid") || lower.Contains("not_found"))
        {
            return TokenStatus.Invalid;
        }

        return TokenStatus.Error;
    }
}
