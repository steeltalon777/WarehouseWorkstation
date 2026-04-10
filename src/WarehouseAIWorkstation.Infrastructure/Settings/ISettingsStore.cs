using WarehouseAIWorkstation.Domain.Settings;
using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Infrastructure.Settings;

public interface ISettingsStore
{
    Task<Result<AppSettings>> LoadAsync(CancellationToken ct = default);

    Task<Result> SaveAsync(AppSettings settings, CancellationToken ct = default);

    Task<Result<AppSettings>> ResetToDefaultsAsync(CancellationToken ct = default);
}
