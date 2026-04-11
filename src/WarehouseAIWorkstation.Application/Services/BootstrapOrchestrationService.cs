using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Application.Contracts;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Integrations.Sync.Clients;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class BootstrapOrchestrationService : IBootstrapOrchestrationService
{
    private static readonly string[] KnownSecretKeys =
    [
        AppSecretNames.HumanUserToken,
        AppSecretNames.AiApiKey,
        AppSecretNames.AiSyncUserToken,
        AppSecretNames.AiSyncDeviceToken,
        AppSecretNames.RootUserToken,
        AppSecretNames.DeviceToken
    ];

    private readonly ISyncDiagnosticsClient _syncDiagnosticsClient;
    private readonly IAuthContextClient _authContextClient;
    private readonly IDeviceTokenValidator _deviceTokenValidator;
    private readonly IBootstrapSyncClient _bootstrapSyncClient;
    private readonly IBootstrapStateStore _bootstrapStateStore;
    private readonly ISettingsStore _settingsStore;
    private readonly ISecretStore _secretStore;
    private readonly ILogger<BootstrapOrchestrationService> _logger;

    public BootstrapOrchestrationService(
        ISyncDiagnosticsClient syncDiagnosticsClient,
        IAuthContextClient authContextClient,
        IDeviceTokenValidator deviceTokenValidator,
        IBootstrapSyncClient bootstrapSyncClient,
        IBootstrapStateStore bootstrapStateStore,
        ISettingsStore settingsStore,
        ISecretStore secretStore,
        ILogger<BootstrapOrchestrationService> logger)
    {
        _syncDiagnosticsClient = syncDiagnosticsClient;
        _authContextClient = authContextClient;
        _deviceTokenValidator = deviceTokenValidator;
        _bootstrapSyncClient = bootstrapSyncClient;
        _bootstrapStateStore = bootstrapStateStore;
        _settingsStore = settingsStore;
        _secretStore = secretStore;
        _logger = logger;
    }

    public async Task<BootstrapResult> ValidateBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default)
    {
        var validation = await ValidateCoreAsync(syncServerUrl, rootUserToken, deviceToken, progress, ct);
        return validation.Result;
    }

    public Task<BootstrapResult> ExecuteBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default)
    {
        return ExecuteInternalAsync(syncServerUrl, rootUserToken, deviceToken, isReBootstrap: false, progress, ct);
    }

    public Task<BootstrapResult> ExecuteReBootstrapAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress = null,
        CancellationToken ct = default)
    {
        return ExecuteInternalAsync(syncServerUrl, rootUserToken, deviceToken, isReBootstrap: true, progress, ct);
    }

    private async Task<BootstrapResult> ExecuteInternalAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        bool isReBootstrap,
        IProgress<BootstrapAttemptState>? progress,
        CancellationToken ct)
    {
        var normalizedUrl = syncServerUrl.Trim();
        var normalizedRootToken = rootUserToken.Trim();
        var normalizedDeviceToken = deviceToken.Trim();

        var validation = await ValidateCoreAsync(normalizedUrl, normalizedRootToken, normalizedDeviceToken, progress, ct);
        var steps = validation.Result.StepResults.ToList();
        if (!validation.Result.IsSuccess)
        {
            progress?.Report(BootstrapAttemptState.Failed);
            return validation.Result;
        }

        ExecutionBackup? backup = null;
        if (isReBootstrap)
        {
            backup = await CreateBackupAsync(ct);
            _logger.LogInformation("Re-bootstrap will keep active configuration unchanged until final success");
            steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.SavePreparedConfig));
        }
        else
        {
            progress?.Report(BootstrapAttemptState.Saving);
            var preparedSave = await SavePreparedConfigAsync(normalizedUrl, normalizedRootToken, normalizedDeviceToken, ct);
            if (!preparedSave.IsSuccess)
            {
                steps.Add(BootstrapValidationResult.Failure(
                    BootstrapStepNames.SavePreparedConfig,
                    preparedSave.Error ?? "Failed to save prepared bootstrap config.",
                    preparedSave.ErrorCode));
                progress?.Report(BootstrapAttemptState.Failed);
                return BootstrapResult.Failure(
                    preparedSave.Error ?? "Failed to save prepared bootstrap config.",
                    preparedSave.ErrorCode,
                    steps);
            }

            steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.SavePreparedConfig));
        }

        progress?.Report(BootstrapAttemptState.Syncing);
        var syncResult = await _bootstrapSyncClient.RunInitialSetupAsync(normalizedUrl, normalizedRootToken, normalizedDeviceToken, ct);
        if (!syncResult.IsSuccess || syncResult.Value is null || !syncResult.Value.IsSuccess)
        {
            var errorMessage = syncResult.Error ?? syncResult.Value?.Message ?? "Bootstrap sync failed.";
            var errorCode = syncResult.ErrorCode ?? "bootstrap_sync_failed";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.BootstrapSync, errorMessage, errorCode));
            progress?.Report(BootstrapAttemptState.Failed);
            return BootstrapResult.Failure(errorMessage, errorCode, steps);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.BootstrapSync));

        var finalizeResult = await SaveSuccessfulConfigAsync(
            normalizedUrl,
            normalizedRootToken,
            normalizedDeviceToken,
            syncResult.Value.RootUserIdentity ?? validation.RootUserIdentity,
            syncResult.Value.ProtocolVersion,
            ct);
        if (!finalizeResult.IsSuccess)
        {
            if (backup is not null)
            {
                await RestoreBackupAsync(backup, ct);
            }

            var errorMessage = finalizeResult.Error ?? "Failed to complete bootstrap state.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.CompleteState, errorMessage, finalizeResult.ErrorCode));
            progress?.Report(BootstrapAttemptState.Failed);
            return BootstrapResult.Failure(errorMessage, finalizeResult.ErrorCode, steps);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.CompleteState));
        progress?.Report(BootstrapAttemptState.Completed);
        return BootstrapResult.Success(steps);
    }

    private async Task<ValidationContext> ValidateCoreAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        IProgress<BootstrapAttemptState>? progress,
        CancellationToken ct)
    {
        var steps = new List<BootstrapValidationResult>();
        progress?.Report(BootstrapAttemptState.Validating);

        if (!Uri.TryCreate(syncServerUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(rootUserToken)
            || string.IsNullOrWhiteSpace(deviceToken))
        {
            const string message = "SyncServer URL, Root User Token, and Device Token are required. URL must be absolute http/https.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.LocalValidation, message, "bootstrap_validation_error"));
            return new ValidationContext(BootstrapResult.Failure(message, "bootstrap_validation_error", steps), null);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.LocalValidation));

        progress?.Report(BootstrapAttemptState.CheckingServer);
        var healthResult = await _syncDiagnosticsClient.CheckHealthAsync(syncServerUrl, ct);
        if (!healthResult.IsSuccess || healthResult.Value is null || !healthResult.Value.IsAvailable)
        {
            var errorMessage = healthResult.Error ?? healthResult.Value?.Message ?? "Sync health check failed.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.ServerHealth, errorMessage, healthResult.ErrorCode));
            return new ValidationContext(BootstrapResult.Failure(errorMessage, healthResult.ErrorCode, steps), null);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.ServerHealth));

        var readyResult = await _syncDiagnosticsClient.CheckReadyAsync(syncServerUrl, ct);
        if (!readyResult.IsSuccess || readyResult.Value is null || !readyResult.Value.IsAvailable)
        {
            var errorMessage = readyResult.Error ?? readyResult.Value?.Message ?? "Sync ready check failed.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.ServerReady, errorMessage, readyResult.ErrorCode));
            return new ValidationContext(BootstrapResult.Failure(errorMessage, readyResult.ErrorCode, steps), null);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.ServerReady));

        progress?.Report(BootstrapAttemptState.CheckingRootToken);
        var authResult = await _authContextClient.GetAuthContextAsync(syncServerUrl, rootUserToken, ct);
        if (!authResult.IsSuccess || authResult.Value is null)
        {
            var errorMessage = authResult.Error ?? "Root token validation failed.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.RootToken, errorMessage, authResult.ErrorCode));
            return new ValidationContext(BootstrapResult.Failure(errorMessage, authResult.ErrorCode, steps), null);
        }

        if (!authResult.Value.IsRoot)
        {
            const string message = "Initial setup is allowed only for a root user.";
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.RootToken, message, "bootstrap_root_required"));
            return new ValidationContext(BootstrapResult.Failure(message, "bootstrap_root_required", steps), null);
        }

        var rootIdentity = ResolveRootIdentity(authResult.Value);
        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.RootToken));

        progress?.Report(BootstrapAttemptState.CheckingDeviceToken);
        var deviceResult = await _deviceTokenValidator.ValidateAsync(syncServerUrl, deviceToken, ct);
        if (!deviceResult.IsSuccess || deviceResult.Value is null || !deviceResult.Value.IsValid)
        {
            var errorMessage = deviceResult.Error ?? deviceResult.Value?.Message ?? "Device token validation failed.";
            var errorCode = deviceResult.ErrorCode ?? deviceResult.Value?.ErrorCode;
            steps.Add(BootstrapValidationResult.Failure(BootstrapStepNames.DeviceToken, errorMessage, errorCode));
            return new ValidationContext(BootstrapResult.Failure(errorMessage, errorCode, steps), rootIdentity);
        }

        steps.Add(BootstrapValidationResult.Success(BootstrapStepNames.DeviceToken));
        return new ValidationContext(BootstrapResult.Success(steps), rootIdentity);
    }

    private async Task<Result> SavePreparedConfigAsync(string syncServerUrl, string rootUserToken, string deviceToken, CancellationToken ct)
    {
        var stateSave = await _bootstrapStateStore.SaveAsync(new BootstrapConfig
        {
            State = BootstrapState.NotCompleted,
            SyncServerUrl = syncServerUrl,
            CompletedAt = null,
            RootUserIdentity = null,
            ProtocolVersion = 1
        }, ct);
        if (!stateSave.IsSuccess)
        {
            return stateSave;
        }

        var rootSave = await _secretStore.SetAsync(AppSecretNames.RootUserToken, rootUserToken, ct);
        if (!rootSave.IsSuccess)
        {
            return rootSave;
        }

        return await _secretStore.SetAsync(AppSecretNames.DeviceToken, deviceToken, ct);
    }

    private async Task<Result> SaveSuccessfulConfigAsync(
        string syncServerUrl,
        string rootUserToken,
        string deviceToken,
        string? rootUserIdentity,
        int? protocolVersion,
        CancellationToken ct)
    {
        var rootSave = await _secretStore.SetAsync(AppSecretNames.RootUserToken, rootUserToken, ct);
        if (!rootSave.IsSuccess)
        {
            return rootSave;
        }

        var deviceSave = await _secretStore.SetAsync(AppSecretNames.DeviceToken, deviceToken, ct);
        if (!deviceSave.IsSuccess)
        {
            return deviceSave;
        }

        var completed = new BootstrapConfig
        {
            State = BootstrapState.Completed,
            SyncServerUrl = syncServerUrl,
            CompletedAt = DateTimeOffset.UtcNow,
            RootUserIdentity = rootUserIdentity,
            ProtocolVersion = protocolVersion ?? 1
        };

        return await _bootstrapStateStore.SaveAsync(completed, ct);
    }

    private async Task<ExecutionBackup> CreateBackupAsync(CancellationToken ct)
    {
        var settingsResult = await _settingsStore.LoadAsync(ct);
        var settings = settingsResult.IsSuccess && settingsResult.Value is not null
            ? settingsResult.Value.Clone()
            : AppSettings.CreateDefault();

        var secrets = new Dictionary<string, string?>();
        foreach (var key in KnownSecretKeys)
        {
            var valueResult = await _secretStore.GetAsync(key, ct);
            secrets[key] = valueResult.IsSuccess ? valueResult.Value : null;
        }

        return new ExecutionBackup(settings, secrets);
    }

    private async Task RestoreBackupAsync(ExecutionBackup backup, CancellationToken ct)
    {
        _logger.LogWarning("Restoring settings and secrets after failed re-bootstrap finalization");

        var settingsRestore = await _settingsStore.SaveAsync(backup.Settings.Clone(), ct);
        if (!settingsRestore.IsSuccess)
        {
            _logger.LogError("Failed to restore settings after re-bootstrap failure. ErrorCode={ErrorCode}, Error={Error}", settingsRestore.ErrorCode, settingsRestore.Error);
        }

        foreach (var pair in backup.Secrets)
        {
            Result secretRestore;
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                secretRestore = await _secretStore.RemoveAsync(pair.Key, ct);
            }
            else
            {
                secretRestore = await _secretStore.SetAsync(pair.Key, pair.Value!, ct);
            }

            if (!secretRestore.IsSuccess)
            {
                _logger.LogError(
                    "Failed to restore secret after re-bootstrap failure. SecretKey={SecretKey}, ErrorCode={ErrorCode}, Error={Error}",
                    pair.Key,
                    secretRestore.ErrorCode,
                    secretRestore.Error);
            }
        }
    }

    private static string? ResolveRootIdentity(Integrations.Sync.Models.AuthContextResponse authContext)
    {
        if (!string.IsNullOrWhiteSpace(authContext.Username))
        {
            return authContext.Username;
        }

        return string.IsNullOrWhiteSpace(authContext.Role) ? null : authContext.Role;
    }

    private sealed record ValidationContext(BootstrapResult Result, string? RootUserIdentity);

    private sealed record ExecutionBackup(AppSettings Settings, IReadOnlyDictionary<string, string?> Secrets);
}
