namespace WarehouseAIWorkstation.Domain.Users;

/// <summary>
/// Local sync token status for a user binding.
/// </summary>
public enum TokenStatus
{
    Unknown = 0,
    Valid = 1,
    Denied = 2,
    Invalid = 3,
    Error = 4
}
