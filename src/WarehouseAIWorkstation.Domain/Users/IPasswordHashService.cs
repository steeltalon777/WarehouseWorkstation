using WarehouseAIWorkstation.Shared.Results;

namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Password hashing and verification service.
/// </summary>
public interface IPasswordHashService
{
    Result<string> Hash(string password);
    Result<bool> Verify(string password, string hash);
    bool NeedsMigration(string hash);
}
