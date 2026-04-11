using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class LogoutService : ILogoutService
{
    private readonly ICurrentSessionService _currentSessionService;
    private readonly ILogger<LogoutService> _logger;

    public LogoutService(
        ICurrentSessionService currentSessionService,
        ILogger<LogoutService> logger)
    {
        _currentSessionService = currentSessionService;
        _logger = logger;
    }

    public Task<Result> LogoutAsync(CancellationToken ct = default)
    {
        var session = _currentSessionService.CurrentSession;
        if (session is not null)
        {
            _logger.LogInformation(
                "Logging out user {UserId} ({DisplayName}).",
                session.LocalUserId,
                session.DisplayName);
        }

        _currentSessionService.ClearSession();
        return Task.FromResult(Result.Success());
    }
}
