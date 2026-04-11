using WarehouseAIWorkstation.Domain.Bootstrap;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Bootstrap;

/// <summary>
/// Интерфейс хранилища состояния bootstrap.
/// </summary>
public interface IBootstrapStateStore
{
    /// <summary>
    /// Загрузить текущую конфигурацию bootstrap.
    /// </summary>
    Task<Result<BootstrapConfig>> LoadAsync(CancellationToken ct = default);

    /// <summary>
    /// Сохранить конфигурацию bootstrap.
    /// </summary>
    Task<Result> SaveAsync(BootstrapConfig config, CancellationToken ct = default);

    /// <summary>
    /// Сбросить состояние bootstrap (для re-bootstrap).
    /// </summary>
    Task<Result> ResetAsync(CancellationToken ct = default);
}
