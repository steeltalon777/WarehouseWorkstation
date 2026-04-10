using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Infrastructure.Serialization;
using WarehouseAIWorkstation.Shared.IO;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Settings;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly string _settingsFilePath;
    private readonly ILogger<JsonSettingsStore> _logger;

    public JsonSettingsStore(ILogger<JsonSettingsStore> logger)
    {
        _logger = logger;
        _settingsFilePath = AppDataPaths.SettingsFilePath;
    }

    public async Task<Result<AppSettings>> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Loading settings from {SettingsFilePath}", _settingsFilePath);

            if (!File.Exists(_settingsFilePath))
            {
                _logger.LogInformation("Settings file not found. Using defaults from {SettingsFilePath}", _settingsFilePath);
                return Result<AppSettings>.Success(AppSettings.CreateDefault());
            }

            await using var stream = File.OpenRead(_settingsFilePath);
            var settings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonDefaults.Indented, ct);
            var resolved = settings ?? AppSettings.CreateDefault();

            _logger.LogInformation(
                "Settings loaded from {SettingsFilePath}. Provider={ProviderType}, Model={Model}, SyncBaseUrl={SyncBaseUrl}",
                _settingsFilePath,
                resolved.AiProviderType,
                resolved.AiModel,
                resolved.SyncBaseUrl);

            return Result<AppSettings>.Success(resolved);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Failed to parse settings file {SettingsFilePath}", _settingsFilePath);
            return Result<AppSettings>.Failure($"РќРµ СѓРґР°Р»РѕСЃСЊ РїСЂРѕС‡РёС‚Р°С‚СЊ settings.json: {exception.Message}", "settings_json_invalid");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected settings load failure for {SettingsFilePath}", _settingsFilePath);
            return Result<AppSettings>.Failure($"РћС€РёР±РєР° Р·Р°РіСЂСѓР·РєРё РЅР°СЃС‚СЂРѕРµРє: {exception.Message}", "settings_load_failed");
        }
    }

    public async Task<Result> SaveAsync(AppSettings settings, CancellationToken ct = default)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);

            _logger.LogInformation(
                "Saving settings to {SettingsFilePath}. Provider={ProviderType}, Model={Model}, SyncBaseUrl={SyncBaseUrl}",
                _settingsFilePath,
                settings.AiProviderType,
                settings.AiModel,
                settings.SyncBaseUrl);

            await using var stream = File.Create(_settingsFilePath);
            await JsonSerializer.SerializeAsync(stream, settings, JsonDefaults.Indented, ct);

            _logger.LogInformation("Settings saved to {SettingsFilePath}", _settingsFilePath);
            return Result.Success();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to save settings to {SettingsFilePath}", _settingsFilePath);
            return Result.Failure($"РћС€РёР±РєР° СЃРѕС…СЂР°РЅРµРЅРёСЏ РЅР°СЃС‚СЂРѕРµРє: {exception.Message}", "settings_save_failed");
        }
    }

    public async Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Resetting settings to defaults");

        var defaults = AppSettings.CreateDefault();
        var saveResult = await SaveAsync(defaults, ct);
        if (!saveResult.IsSuccess)
        {
            _logger.LogWarning("Settings reset to defaults failed: {Error}", saveResult.Error);
            return Result<AppSettings>.Failure(saveResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ СЃР±СЂРѕСЃРёС‚СЊ РЅР°СЃС‚СЂРѕР№РєРё.", saveResult.ErrorCode);
        }

        _logger.LogInformation("Settings reset to defaults completed");
        return Result<AppSettings>.Success(defaults);
    }
}
