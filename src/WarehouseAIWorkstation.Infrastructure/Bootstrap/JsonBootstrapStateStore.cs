using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Infrastructure.Settings;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Bootstrap;

public sealed class JsonBootstrapStateStore : IBootstrapStateStore
{
    private readonly ISettingsStore _settingsStore;
    private readonly ILogger<JsonBootstrapStateStore> _logger;

    public JsonBootstrapStateStore(
        ISettingsStore settingsStore,
        ILogger<JsonBootstrapStateStore> logger)
    {
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public async Task<Result<BootstrapConfig>> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Loading bootstrap state from settings store");

            var settingsResult = await _settingsStore.LoadAsync(ct);
            if (!settingsResult.IsSuccess || settingsResult.Value is null)
            {
                return Result<BootstrapConfig>.Failure(
                    settingsResult.Error ?? "Ошибка загрузки состояния bootstrap из settings store.",
                    settingsResult.ErrorCode);
            }

            var resolved = BootstrapConfig.FromSettings(settingsResult.Value);
            _logger.LogInformation(
                "Bootstrap state loaded. State={State}, SyncServerUrl={SyncServerUrl}, CompletedAt={CompletedAt}",
                resolved.State,
                resolved.SyncServerUrl,
                resolved.CompletedAt);

            return Result<BootstrapConfig>.Success(resolved);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected bootstrap state load failure");
            return Result<BootstrapConfig>.Failure(
                $"Ошибка загрузки состояния bootstrap: {exception.Message}",
                "bootstrap_load_failed");
        }
    }

    public async Task<Result> SaveAsync(BootstrapConfig config, CancellationToken ct = default)
    {
        try
        {
            var settingsResult = await _settingsStore.LoadAsync(ct);
            if (!settingsResult.IsSuccess || settingsResult.Value is null)
            {
                return Result.Failure(
                    settingsResult.Error ?? "Не удалось загрузить settings для сохранения bootstrap state.",
                    settingsResult.ErrorCode);
            }

            var settings = settingsResult.Value.Clone();
            config.ApplyTo(settings);

            _logger.LogInformation(
                "Saving bootstrap state to settings store. State={State}, SyncServerUrl={SyncServerUrl}",
                config.State,
                config.SyncServerUrl);

            var saveResult = await _settingsStore.SaveAsync(settings, ct);
            if (!saveResult.IsSuccess)
            {
                return saveResult;
            }

            _logger.LogInformation("Bootstrap state saved to settings store");
            return Result.Success();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to save bootstrap state");
            return Result.Failure(
                $"Ошибка сохранения состояния bootstrap: {exception.Message}",
                "bootstrap_save_failed");
        }
    }

    public Task<Result> ResetAsync(CancellationToken ct = default)
    {
        return ResetInternalAsync(ct);
    }

    private async Task<Result> ResetInternalAsync(CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Resetting bootstrap state while preserving active SyncServer URL");

            var settingsResult = await _settingsStore.LoadAsync(ct);
            if (!settingsResult.IsSuccess || settingsResult.Value is null)
            {
                return Result.Failure(
                    settingsResult.Error ?? "Не удалось загрузить settings для сброса bootstrap state.",
                    settingsResult.ErrorCode);
            }

            var currentSettings = settingsResult.Value.Clone();
            var resetConfig = new BootstrapConfig
            {
                State = BootstrapState.NotCompleted,
                SyncServerUrl = currentSettings.SyncBaseUrl,
                CompletedAt = null,
                RootUserIdentity = null,
                ProtocolVersion = currentSettings.BootstrapProtocolVersion
            };

            resetConfig.ApplyTo(currentSettings);
            var saveResult = await _settingsStore.SaveAsync(currentSettings, ct);
            if (!saveResult.IsSuccess)
            {
                return saveResult;
            }

            _logger.LogInformation("Bootstrap state reset completed");
            return Result.Success();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to reset bootstrap state");
            return Result.Failure(
                $"Ошибка сброса состояния bootstrap: {exception.Message}",
                "bootstrap_reset_failed");
        }
    }
}
