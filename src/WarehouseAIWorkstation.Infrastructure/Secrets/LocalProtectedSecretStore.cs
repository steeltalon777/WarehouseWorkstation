using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WarehouseAIWorkstation.Infrastructure.Serialization;
using WarehouseAIWorkstation.Shared.IO;
using WarehouseAIWorkstation.Shared.Logging;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Secrets;

[SupportedOSPlatform("windows")]
public sealed class LocalProtectedSecretStore : ISecretStore
{
    private readonly string _secretFilePath;
    private readonly ILogger<LocalProtectedSecretStore> _logger;

    public LocalProtectedSecretStore(ILogger<LocalProtectedSecretStore> logger)
    {
        _logger = logger;
        _secretFilePath = AppDataPaths.SecretsFilePath;
    }

    public async Task<Result<string?>> GetAsync(string key, CancellationToken ct = default)
    {
        _logger.LogDebug("Loading secret {SecretKey} from {SecretFilePath}", key, _secretFilePath);

        var dictionaryResult = await LoadDictionaryAsync(ct);
        if (!dictionaryResult.IsSuccess)
        {
            return Result<string?>.Failure(dictionaryResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", dictionaryResult.ErrorCode);
        }

        dictionaryResult.Value!.TryGetValue(key, out var value);
        _logger.LogInformation(
            "Secret {SecretKey} loaded: {SecretSummary}",
            key,
            LogSanitizer.SecretPresence(value));

        return Result<string?>.Success(value);
    }

    public async Task<Result> SetAsync(string key, string value, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Saving secret {SecretKey}: {SecretSummary}",
            key,
            LogSanitizer.SecretPresence(value));

        var dictionaryResult = await LoadDictionaryAsync(ct);
        if (!dictionaryResult.IsSuccess)
        {
            return Result.Failure(dictionaryResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", dictionaryResult.ErrorCode);
        }

        dictionaryResult.Value![key] = value;
        return await SaveDictionaryAsync(dictionaryResult.Value, ct);
    }

    public async Task<Result> RemoveAsync(string key, CancellationToken ct = default)
    {
        _logger.LogInformation("Removing secret {SecretKey}", key);

        var dictionaryResult = await LoadDictionaryAsync(ct);
        if (!dictionaryResult.IsSuccess)
        {
            return Result.Failure(dictionaryResult.Error ?? "РќРµ СѓРґР°Р»РѕСЃСЊ Р·Р°РіСЂСѓР·РёС‚СЊ СЃРµРєСЂРµС‚С‹.", dictionaryResult.ErrorCode);
        }

        dictionaryResult.Value!.Remove(key);
        return await SaveDictionaryAsync(dictionaryResult.Value, ct);
    }

    private async Task<Result<Dictionary<string, string>>> LoadDictionaryAsync(CancellationToken ct)
    {
        try
        {
            if (!File.Exists(_secretFilePath))
            {
                _logger.LogDebug("Secret store file not found at {SecretFilePath}. Starting with empty dictionary", _secretFilePath);
                return Result<Dictionary<string, string>>.Success(new Dictionary<string, string>());
            }

            var encryptedBytes = await File.ReadAllBytesAsync(_secretFilePath, ct);
            var bytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
            var json = Encoding.UTF8.GetString(bytes);
            var values = JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonDefaults.Indented)
                ?? new Dictionary<string, string>();

            _logger.LogDebug("Secret dictionary loaded from {SecretFilePath} with {SecretCount} entries", _secretFilePath, values.Count);
            return Result<Dictionary<string, string>>.Success(values);
        }
        catch (CryptographicException exception)
        {
            _logger.LogError(exception, "Failed to decrypt secret store {SecretFilePath}", _secretFilePath);
            return Result<Dictionary<string, string>>.Failure($"РќРµ СѓРґР°Р»РѕСЃСЊ СЂР°СЃС€РёС„СЂРѕРІР°С‚СЊ СЃРµРєСЂРµС‚С‹: {exception.Message}", "secret_decrypt_failed");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Secret store JSON is invalid at {SecretFilePath}", _secretFilePath);
            return Result<Dictionary<string, string>>.Failure($"Р¤Р°Р№Р» СЃРµРєСЂРµС‚РѕРІ РїРѕРІСЂРµР¶РґРµРЅ: {exception.Message}", "secret_json_invalid");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unexpected secret load failure for {SecretFilePath}", _secretFilePath);
            return Result<Dictionary<string, string>>.Failure($"РћС€РёР±РєР° С‡С‚РµРЅРёСЏ СЃРµРєСЂРµС‚РѕРІ: {exception.Message}", "secret_load_failed");
        }
    }

    private async Task<Result> SaveDictionaryAsync(Dictionary<string, string> values, CancellationToken ct)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_secretFilePath)!);
            var json = JsonSerializer.Serialize(values, JsonDefaults.Indented);
            var bytes = Encoding.UTF8.GetBytes(json);
            var encryptedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            await File.WriteAllBytesAsync(_secretFilePath, encryptedBytes, ct);

            _logger.LogDebug("Secret dictionary saved to {SecretFilePath} with {SecretCount} entries", _secretFilePath, values.Count);
            return Result.Success();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to save secret store to {SecretFilePath}", _secretFilePath);
            return Result.Failure($"РћС€РёР±РєР° СЃРѕС…СЂР°РЅРµРЅРёСЏ СЃРµРєСЂРµС‚РѕРІ: {exception.Message}", "secret_save_failed");
        }
    }
}
