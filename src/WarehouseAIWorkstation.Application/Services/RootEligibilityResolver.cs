using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class RootEligibilityResolver : IRootEligibilityResolver
{
    private readonly ISecretStore _secretStore;
    private readonly IAuthContextClient _authContextClient;
    private readonly ISettingsService _settingsService;
    private readonly ILogger<RootEligibilityResolver> _logger;

    public RootEligibilityResolver(
        ISecretStore secretStore,
        IAuthContextClient authContextClient,
        ISettingsService settingsService,
        ILogger<RootEligibilityResolver> logger)
    {
        _secretStore = secretStore;
        _authContextClient = authContextClient;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<RootEligibilityResult> ResolveAsync(CancellationToken ct = default)
    {
        // Load settings to get SyncServer URL
        var settingsResult = await _settingsService.LoadAsync(ct);
        if (!settingsResult.IsSuccess || settingsResult.Value is null || string.IsNullOrWhiteSpace(settingsResult.Value.SyncBaseUrl))
        {
            _logger.LogWarning("Cannot resolve root eligibility: SyncServer URL is not configured.");
            return RootEligibilityResult.Denied(
                "SyncServer URL не настроен. Завершите bootstrap перед повторной настройкой.",
                "root_sync_url_missing");
        }

        var syncServerUrl = settingsResult.Value.SyncBaseUrl;

        // Load root token from secrets
        var tokenResult = await _secretStore.GetAsync(Domain.Settings.AppSecretNames.RootUserToken, ct);
        if (!tokenResult.IsSuccess || string.IsNullOrWhiteSpace(tokenResult.Value))
        {
            _logger.LogWarning("Cannot resolve root eligibility: Root User Token is not available.");
            return RootEligibilityResult.Denied(
                "Root User Token отсутствует. Повторный bootstrap недоступен.",
                "root_token_missing");
        }

        var rootToken = tokenResult.Value!;

        // Check auth context to confirm current token is root
        try
        {
            var authResult = await _authContextClient.GetAuthContextAsync(syncServerUrl, rootToken, ct);
            if (!authResult.IsSuccess || authResult.Value is null)
            {
                var error = authResult.Error ?? "Не удалось проверить root-контекст.";
                _logger.LogWarning("Root eligibility check failed: auth context error. Error={Error}", error);
                return RootEligibilityResult.Error(
                    $"Ошибка проверки root-контекста: {error}",
                    authResult.ErrorCode ?? "root_auth_context_error");
            }

            if (!authResult.Value.IsRoot)
            {
                _logger.LogInformation("Root eligibility denied: current token is not root. Role={Role}, Username={Username}",
                    authResult.Value.Role, authResult.Value.Username);
                return RootEligibilityResult.Denied(
                    $"Текущий токен не является root-токеном. Роль: {authResult.Value.Role ?? "не указана"}.",
                    "root_token_not_root");
            }

            var identity = ResolveRootIdentity(authResult.Value);
            _logger.LogInformation("Root eligibility confirmed: IsRoot=true, Identity={Identity}", identity);
            return RootEligibilityResult.Allowed(identity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Root eligibility check threw an exception.");
            return RootEligibilityResult.Error(
                $"Исключение при проверке root-контекста: {ex.Message}",
                "root_eligibility_exception");
        }
    }

    private static string ResolveRootIdentity(Integrations.Sync.Models.AuthContextResponse authContext)
    {
        if (!string.IsNullOrWhiteSpace(authContext.Username))
        {
            return authContext.Username;
        }

        return string.IsNullOrWhiteSpace(authContext.Role) ? "root" : authContext.Role;
    }
}
