using WarehouseAIWorkstation.Domain.AI;
using WarehouseAIWorkstation.Domain.Settings;

namespace WarehouseAIWorkstation.Application.Contracts;

public interface IModelProfileService
{
    IReadOnlyList<ModelProfile> GetBuiltInProfiles();

    ModelProfile? GetByName(string profileName);

    ModelProfile BuildFromSettings(AppSettings settings);
}
