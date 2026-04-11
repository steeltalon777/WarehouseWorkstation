namespace WarehouseAIWorkstation.Domain.Bootstrap;

/// <summary>
/// Represents the root eligibility state for re-bootstrap access.
/// </summary>
public enum RootEligibilityState
{
    Unknown = 0,
    Checking = 1,
    Allowed = 2,
    Denied = 3,
    Error = 4
}
