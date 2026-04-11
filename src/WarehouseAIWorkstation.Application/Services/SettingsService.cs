using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Secrets;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Application.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly ISettingsStore _settingsStore;
    private readonly ISecretStore _secretStore;
    private readonly ILogger<SettingsService> _logger;

    public SettingsService(
        ISettingsStore settingsStore,
        ISecretStore secretStore,
        ILogger<SettingsService> logger)
    {
        _settingsStore = settingsStore;
        _secretStore = secretStore;
        _logger = logger;
    }

    public async Task<Result<AppSettings>> LoadAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading application settings");
        var result = await _settingsStore.LoadAsync(cancellationToken);

        if (result.IsSuccess && result.Value is not null)
        {
            _logger.LogInformation(
                "Settings loaded. Provider={ProviderType}, Model={Model}, SyncBaseUrl={SyncBaseUrl}, BootstrapState={BootstrapState}",
                result.Value.AiProviderType,
                result.Value.AiModel,
                result.Value.SyncBaseUrl,
                result.Value.BootstrapState);
        }
        else
        {
            _logger.LogWarning("Settings load failed: {Error}", result.Error);
        }

        return result;
    }

    public async Task<Result> SaveAsync(AppSettings settings, SecretSettings secrets, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Saving settings. Provider={ProviderType}, Model={Model}, SyncBaseUrl={SyncBaseUrl}, AiApiKey={AiApiKeySummary}, HumanToken={HumanTokenSummary}, AiSyncUserToken={AiSyncUserTokenSummary}, AiSyncDeviceToken={AiSyncDeviceTokenSummary}",
            settings.AiProviderType,
            settings.AiModel,
            settings.SyncBaseUrl,
            LogSanitizer.SecretPresence(secrets.AiApiKey),
            LogSanitizer.SecretPresence(secrets.HumanUserToken),
            LogSanitizer.SecretPresence(secrets.AiSyncUserToken),
            LogSanitizer.SecretPresence(secrets.AiSyncDeviceToken));

        var currentSettingsResult = await _settingsStore.LoadAsync(cancellationToken);
        if (!currentSettingsResult.IsSuccess || currentSettingsResult.Value is null)
        {
            _logger.LogWarning("Current settings load failed during save: {Error}", currentSettingsResult.Error);
            return Result.Failure(currentSettingsResult.Error ?? "Не удалось загрузить текущие настройки перед сохранением.", currentSettingsResult.ErrorCode);
        }

        var mergedSettings = MergeProtectedSettings(settings, currentSettingsResult.Value);
        var saveSettingsResult = await _settingsStore.SaveAsync(mergedSettings, cancellationToken);
        if (!saveSettingsResult.IsSuccess)
        {
            _logger.LogWarning("Settings persistence failed: {Error}", saveSettingsResult.Error);
            return saveSettingsResult;
        }

        var currentSecretsResult = await LoadSecretsAsync(cancellationToken);
        if (!currentSecretsResult.IsSuccess || currentSecretsResult.Value is null)
        {
            _logger.LogWarning("Current secrets load failed during save: {Error}", currentSecretsResult.Error);
            return Result.Failure(currentSecretsResult.Error ?? "Не удалось загрузить текущие секреты.", currentSecretsResult.ErrorCode);
        }

        var mergedSecrets = currentSecretsResult.Value.Clone();
        if (!string.IsNullOrWhiteSpace(secrets.HumanUserToken))
        {
            mergedSecrets.HumanUserToken = secrets.HumanUserToken;
        }

        if (!string.IsNullOrWhiteSpace(secrets.AiApiKey))
        {
            mergedSecrets.AiApiKey = secrets.AiApiKey;
        }

        if (!string.IsNullOrWhiteSpace(secrets.AiSyncUserToken))
        {
            mergedSecrets.AiSyncUserToken = secrets.AiSyncUserToken;
        }

        if (!string.IsNullOrWhiteSpace(secrets.AiSyncDeviceToken))
        {
            mergedSecrets.AiSyncDeviceToken = secrets.AiSyncDeviceToken;
        }

        foreach (var pair in GetSecretPairs(mergedSecrets))
        {
            var setResult = await _secretStore.SetAsync(pair.Key, pair.Value, cancellationToken);
            if (!setResult.IsSuccess)
            {
                _logger.LogWarning("Secret save failed for {SecretKey}: {Error}", pair.Key, setResult.Error);
                return setResult;
            }
        }

        _logger.LogInformation("Settings and secrets saved successfully");
        return Result.Success();
    }

    public async Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Resetting settings to defaults");

        var currentSettingsResult = await _settingsStore.LoadAsync(cancellationToken);
        if (!currentSettingsResult.IsSuccess || currentSettingsResult.Value is null)
        {
            _logger.LogWarning("Current settings load failed during reset: {Error}", currentSettingsResult.Error);
            return Result<AppSettings>.Failure(currentSettingsResult.Error ?? "Не удалось загрузить текущие настройки.", currentSettingsResult.ErrorCode);
        }

        var defaults = MergeProtectedSettings(AppSettings.CreateDefault(), currentSettingsResult.Value);
        var saveResult = await _settingsStore.SaveAsync(defaults, cancellationToken);
        if (!saveResult.IsSuccess)
        {
            _logger.LogWarning("Settings reset to defaults failed: {Error}", saveResult.Error);
            return Result<AppSettings>.Failure(saveResult.Error ?? "Не удалось сбросить настройки.", saveResult.ErrorCode);
        }

        _logger.LogInformation("Settings reset to defaults completed");
        return Result<AppSettings>.Success(defaults);
    }

    public async Task<Result<SecretSettings>> LoadSecretsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading secret settings");

        var secretSettings = new SecretSettings();

        foreach (var key in GetSecretKeys())
        {
            var valueResult = await _secretStore.GetAsync(key, cancellationToken);
            if (!valueResult.IsSuccess)
            {
                _logger.LogWarning("Secret load failed for {SecretKey}: {Error}", key, valueResult.Error);
                return Result<SecretSettings>.Failure(valueResult.Error ?? "Не удалось загрузить секреты.", valueResult.ErrorCode);
            }

            AssignSecret(secretSettings, key, valueResult.Value);
        }

        _logger.LogInformation(
            "Secret settings loaded. HumanToken={HumanTokenSummary}, AiApiKey={AiApiKeySummary}, AiSyncUserToken={AiSyncUserTokenSummary}, AiSyncDeviceToken={AiSyncDeviceTokenSummary}, RootUserToken={RootUserTokenSummary}, DeviceToken={DeviceTokenSummary}",
            LogSanitizer.SecretPresence(secretSettings.HumanUserToken),
            LogSanitizer.SecretPresence(secretSettings.AiApiKey),
            LogSanitizer.SecretPresence(secretSettings.AiSyncUserToken),
            LogSanitizer.SecretPresence(secretSettings.AiSyncDeviceToken),
            LogSanitizer.SecretPresence(secretSettings.RootUserToken),
            LogSanitizer.SecretPresence(secretSettings.DeviceToken));

        return Result<SecretSettings>.Success(secretSettings);
    }

    private static AppSettings MergeProtectedSettings(AppSettings candidate, AppSettings current)
    {
        var merged = candidate.Clone();
        merged.SyncBaseUrl = current.SyncBaseUrl;
        merged.BootstrapState = current.BootstrapState;
        merged.BootstrapCompletedAt = current.BootstrapCompletedAt;
        merged.BootstrapRootUserIdentity = current.BootstrapRootUserIdentity;
        merged.BootstrapProtocolVersion = current.BootstrapProtocolVersion;
        merged.LocalUsers = current.LocalUsers.Select(user => user.Clone()).ToList();
        merged.LocalUserBindings = current.LocalUserBindings.Select(binding => binding.Clone()).ToList();
        return merged;
    }

    private static IEnumerable<KeyValuePair<string, string>> GetSecretPairs(SecretSettings secrets)
    {
        yield return new KeyValuePair<string, string>(AppSecretNames.HumanUserToken, secrets.HumanUserToken);
        yield return new KeyValuePair<string, string>(AppSecretNames.AiApiKey, secrets.AiApiKey);
        yield return new KeyValuePair<string, string>(AppSecretNames.AiSyncUserToken, secrets.AiSyncUserToken);
        yield return new KeyValuePair<string, string>(AppSecretNames.AiSyncDeviceToken, secrets.AiSyncDeviceToken);
        yield return new KeyValuePair<string, string>(AppSecretNames.RootUserToken, secrets.RootUserToken);
        yield return new KeyValuePair<string, string>(AppSecretNames.DeviceToken, secrets.DeviceToken);
    }

    private static IEnumerable<string> GetSecretKeys()
    {
        yield return AppSecretNames.HumanUserToken;
        yield return AppSecretNames.AiApiKey;
        yield return AppSecretNames.AiSyncUserToken;
        yield return AppSecretNames.AiSyncDeviceToken;
        yield return AppSecretNames.RootUserToken;
        yield return AppSecretNames.DeviceToken;
    }

    private static void AssignSecret(SecretSettings target, string key, string? value)
    {
        value ??= string.Empty;

        switch (key)
        {
            case AppSecretNames.HumanUserToken:
                target.HumanUserToken = value;
                break;
            case AppSecretNames.AiApiKey:
                target.AiApiKey = value;
                break;
            case AppSecretNames.AiSyncUserToken:
                target.AiSyncUserToken = value;
                break;
            case AppSecretNames.AiSyncDeviceToken:
                target.AiSyncDeviceToken = value;
                break;
            case AppSecretNames.RootUserToken:
                target.RootUserToken = value;
                break;
            case AppSecretNames.DeviceToken:
                target.DeviceToken = value;
                break;
        }
    }
}
