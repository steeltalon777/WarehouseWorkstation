using WarehouseAIWorkstation.Integrations.Sync.Models;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Integrations.Sync.Clients;

/// <summary>
/// Клиент для валидации Device Token через SyncServer.
/// </summary>
public interface IDeviceTokenValidator
{
    /// <summary>
    /// Проверить валидность Device Token через POST /ping.
    /// </summary>
    /// <param name="baseUrl">Базовый URL SyncServer.</param>
    /// <param name="deviceToken">Device Token для проверки.</param>
    /// <param name="ct">Токен отмены.</param>
    Task<Result<DeviceTokenValidationResult>> ValidateAsync(string baseUrl, string deviceToken, CancellationToken ct = default);
}
