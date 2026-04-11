namespace WarehouseAIWorkstation.Domain.Bootstrap;

public sealed class RootEligibilityResult
{
    public RootEligibilityState State { get; init; }

    public string? Reason { get; init; }

    public string? ErrorCode { get; init; }

    public bool IsAllowed => State == RootEligibilityState.Allowed;

    public static RootEligibilityResult Unknown() => new() { State = RootEligibilityState.Unknown };

    public static RootEligibilityResult Checking() => new() { State = RootEligibilityState.Checking };

    public static RootEligibilityResult Allowed(string? rootIdentity = null) => new()
    {
        State = RootEligibilityState.Allowed,
        Reason = rootIdentity
    };

    public static RootEligibilityResult Denied(string reason, string errorCode = "root_access_denied") => new()
    {
        State = RootEligibilityState.Denied,
        Reason = reason,
        ErrorCode = errorCode
    };

    public static RootEligibilityResult Error(string error, string errorCode = "root_eligibility_error") => new()
    {
        State = RootEligibilityState.Error,
        Reason = error,
        ErrorCode = errorCode
    };
}
