using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Models;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Integrations.AI.Clients;
using WarehouseAIWorkstation.Integrations.AI.Models;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class DiagnosticsService : IDiagnosticsService
{
    private readonly ISettingsService _settingsService;
    private readonly ISyncDiagnosticsClient _syncDiagnosticsClient;
    private readonly IAiProviderDiagnosticsClient _aiProviderDiagnosticsClient;
    private readonly ILogger<DiagnosticsService> _logger;

    public DiagnosticsService(
        ISettingsService settingsService,
        ISyncDiagnosticsClient syncDiagnosticsClient,
        IAiProviderDiagnosticsClient aiProviderDiagnosticsClient,
        ILogger<DiagnosticsService> logger)
    {
        _settingsService = settingsService;
        _syncDiagnosticsClient = syncDiagnosticsClient;
        _aiProviderDiagnosticsClient = aiProviderDiagnosticsClient;
        _logger = logger;
    }

    public async Task<Result<SyncCheckResult>> CheckSyncServerAsync(CancellationToken cancellationToken = default)
    {
        var settingsResult = await _settingsService.LoadAsync(cancellationToken);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("Sync diagnostics aborted because settings could not be loaded: {Error}", settingsResult.Error);
            return Result<SyncCheckResult>.Failure(settingsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ РЅР°СЃС‚СЂРѕР№РєРё.", settingsResult.ErrorCode);
        }

        _logger.LogInformation("Sync diagnostics started. BaseUrl={SyncBaseUrl}, CheckType=health", settingsResult.Value.SyncBaseUrl);
        var result = await _syncDiagnosticsClient.CheckHealthAsync(settingsResult.Value.SyncBaseUrl, cancellationToken);
        LogSyncResult("Sync diagnostics finished", result);
        return result;
    }

    public async Task<Result<AiProviderCheckResult>> CheckAiProviderAsync(CancellationToken cancellationToken = default)
    {
        var settingsResult = await _settingsService.LoadAsync(cancellationToken);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("AI provider diagnostics aborted because settings could not be loaded: {Error}", settingsResult.Error);
            return Result<AiProviderCheckResult>.Failure(settingsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ РЅР°СЃС‚СЂРѕР№РєРё.", settingsResult.ErrorCode);
        }

        var secretsResult = await _settingsService.LoadSecretsAsync(cancellationToken);
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            _logger.LogWarning("AI provider diagnostics aborted because secrets could not be loaded: {Error}", secretsResult.Error);
            return Result<AiProviderCheckResult>.Failure(secretsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", secretsResult.ErrorCode);
        }

        var request = new AiProviderDiagnosticsRequest
        {
            ProviderType = settingsResult.Value.AiProviderType,
            BaseUrl = settingsResult.Value.AiBaseUrl,
            ApiKey = secretsResult.Value.AiApiKey,
            Model = settingsResult.Value.AiModel
        };

        _logger.LogInformation(
            "AI provider diagnostics started. Provider={ProviderType}, BaseUrl={BaseUrl}, Model={Model}, ApiKey={ApiKeySummary}",
            request.ProviderType,
            request.BaseUrl,
            request.Model,
            LogSanitizer.SecretPresence(request.ApiKey));

        var result = await _aiProviderDiagnosticsClient.CheckConnectionAsync(request, cancellationToken);
        LogAiProviderResult("AI provider diagnostics finished", request, result);
        return result;
    }

    public async Task<Result<SyncAuthIdentityResult>> CheckAiIdentityAsync(CancellationToken cancellationToken = default)
    {
        var settingsResult = await _settingsService.LoadAsync(cancellationToken);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("AI identity diagnostics aborted because settings could not be loaded: {Error}", settingsResult.Error);
            return Result<SyncAuthIdentityResult>.Failure(settingsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ РЅР°СЃС‚СЂРѕР№РєРё.", settingsResult.ErrorCode);
        }

        var secretsResult = await _settingsService.LoadSecretsAsync(cancellationToken);
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            _logger.LogWarning("AI identity diagnostics aborted because secrets could not be loaded: {Error}", secretsResult.Error);
            return Result<SyncAuthIdentityResult>.Failure(secretsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", secretsResult.ErrorCode);
        }

        _logger.LogInformation(
            "AI identity diagnostics started. BaseUrl={SyncBaseUrl}, UserToken={UserTokenSummary}",
            settingsResult.Value.SyncBaseUrl,
            LogSanitizer.SecretPresence(secretsResult.Value.AiSyncUserToken));

        var result = await _syncDiagnosticsClient.CheckAuthContextAsync(
            settingsResult.Value.SyncBaseUrl,
            secretsResult.Value.AiSyncUserToken,
            cancellationToken);

        if (result.IsSuccess && result.Value is not null)
        {
            _logger.LogInformation(
                "AI identity diagnostics finished. Authorized={IsAuthorized}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, Username={Username}, Role={Role}, IsRoot={IsRoot}",
                result.Value.IsAuthorized,
                result.Value.StatusCode,
                result.Value.LatencyMs,
                result.Value.Username,
                result.Value.Role,
                result.Value.IsRoot);
        }
        else
        {
            _logger.LogWarning("AI identity diagnostics failed: {Error}", result.Error);
        }

        return result;
    }

    public async Task<Result<DiagnosticsSummary>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Full diagnostics started");

        var settingsResult = await _settingsService.LoadAsync(cancellationToken);
        if (!settingsResult.IsSuccess || settingsResult.Value is null)
        {
            _logger.LogWarning("Full diagnostics failed because settings could not be loaded: {Error}", settingsResult.Error);
            return Result<DiagnosticsSummary>.Failure(settingsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ РЅР°СЃС‚СЂРѕР№РєРё.", settingsResult.ErrorCode);
        }

        var secretsResult = await _settingsService.LoadSecretsAsync(cancellationToken);
        if (!secretsResult.IsSuccess || secretsResult.Value is null)
        {
            _logger.LogWarning("Full diagnostics failed because secrets could not be loaded: {Error}", secretsResult.Error);
            return Result<DiagnosticsSummary>.Failure(secretsResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", secretsResult.ErrorCode);
        }

        var syncHealthResult = await _syncDiagnosticsClient.CheckHealthAsync(settingsResult.Value.SyncBaseUrl, cancellationToken);
        if (!syncHealthResult.IsSuccess)
        {
            _logger.LogWarning("Full diagnostics failed at sync health stage: {Error}", syncHealthResult.Error);
            return Result<DiagnosticsSummary>.Failure(syncHealthResult.Error ?? "РџСЂРѕРІРµСЂРєР° health Р·Р°РІРµСЂС€РёР»Р°СЃСЊ РѕС€РёР±РєРѕР№.", syncHealthResult.ErrorCode);
        }

        var syncReadyResult = await _syncDiagnosticsClient.CheckReadyAsync(settingsResult.Value.SyncBaseUrl, cancellationToken);
        if (!syncReadyResult.IsSuccess)
        {
            _logger.LogWarning("Full diagnostics failed at sync ready stage: {Error}", syncReadyResult.Error);
            return Result<DiagnosticsSummary>.Failure(syncReadyResult.Error ?? "РџСЂРѕРІРµСЂРєР° ready Р·Р°РІРµСЂС€РёР»Р°СЃСЊ РѕС€РёР±РєРѕР№.", syncReadyResult.ErrorCode);
        }

        var aiProviderRequest = new AiProviderDiagnosticsRequest
        {
            ProviderType = settingsResult.Value.AiProviderType,
            BaseUrl = settingsResult.Value.AiBaseUrl,
            ApiKey = secretsResult.Value.AiApiKey,
            Model = settingsResult.Value.AiModel
        };

        var aiProviderResult = await _aiProviderDiagnosticsClient.CheckConnectionAsync(aiProviderRequest, cancellationToken);
        if (!aiProviderResult.IsSuccess)
        {
            _logger.LogWarning("Full diagnostics failed at AI provider stage: {Error}", aiProviderResult.Error);
            return Result<DiagnosticsSummary>.Failure(aiProviderResult.Error ?? "РџСЂРѕРІРµСЂРєР° AI provider Р·Р°РІРµСЂС€РёР»Р°СЃСЊ РѕС€РёР±РєРѕР№.", aiProviderResult.ErrorCode);
        }

        var aiIdentityResult = await _syncDiagnosticsClient.CheckAuthContextAsync(
            settingsResult.Value.SyncBaseUrl,
            secretsResult.Value.AiSyncUserToken,
            cancellationToken);

        if (!aiIdentityResult.IsSuccess)
        {
            _logger.LogWarning("Full diagnostics failed at AI identity stage: {Error}", aiIdentityResult.Error);
            return Result<DiagnosticsSummary>.Failure(aiIdentityResult.Error ?? "РџСЂРѕРІРµСЂРєР° AI identity Р·Р°РІРµСЂС€РёР»Р°СЃСЊ РѕС€РёР±РєРѕР№.", aiIdentityResult.ErrorCode);
        }

        _logger.LogInformation("Full diagnostics completed successfully");

        return Result<DiagnosticsSummary>.Success(
            new DiagnosticsSummary
            {
                SyncHealth = syncHealthResult.Value,
                SyncReady = syncReadyResult.Value,
                AiProvider = aiProviderResult.Value,
                AiIdentity = aiIdentityResult.Value
            });
    }

    private void LogSyncResult(string message, Result<SyncCheckResult> result)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            _logger.LogInformation(
                "{Message}. Available={IsAvailable}, StatusCode={StatusCode}, LatencyMs={LatencyMs}, Summary={Summary}",
                message,
                result.Value.IsAvailable,
                result.Value.StatusCode,
                result.Value.LatencyMs,
                result.Value.Message);
        }
        else
        {
            _logger.LogWarning("{Message} failed: {Error}", message, result.Error);
        }
    }

    private void LogAiProviderResult(string message, AiProviderDiagnosticsRequest request, Result<AiProviderCheckResult> result)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            _logger.LogInformation(
                "{Message}. Provider={ProviderType}, BaseUrl={BaseUrl}, Model={Model}, Available={IsAvailable}, StatusCode={StatusCode}, LatencyMs={LatencyMs}",
                message,
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                result.Value.IsAvailable,
                result.Value.StatusCode,
                result.Value.LatencyMs);
        }
        else
        {
            _logger.LogWarning(
                "{Message} failed. Provider={ProviderType}, BaseUrl={BaseUrl}, Model={Model}, Error={Error}",
                message,
                request.ProviderType,
                request.BaseUrl,
                request.Model,
                result.Error);
        }
    }
}
