namespace WarehouseAIWorkstation.Domain.Bootstrap;

/// <summary>
/// Результат отдельного шага валидации bootstrap.
/// </summary>
public sealed class BootstrapValidationResult
{
    public bool IsSuccess { get; init; }

    public string StepName { get; init; } = string.Empty;

    public string? ErrorMessage { get; init; }

    public string? ErrorCode { get; init; }

    public static BootstrapValidationResult Success(string stepName) => new()
    {
        IsSuccess = true,
        StepName = stepName
    };

    public static BootstrapValidationResult Failure(string stepName, string errorMessage, string? errorCode = null) => new()
    {
        IsSuccess = false,
        StepName = stepName,
        ErrorMessage = errorMessage,
        ErrorCode = errorCode
    };
}

/// <summary>
/// Итоговый результат выполнения bootstrap.
/// </summary>
public sealed class BootstrapResult
{
    public bool IsSuccess { get; init; }

    public string? ErrorMessage { get; init; }

    public string? ErrorCode { get; init; }

    public IReadOnlyList<BootstrapValidationResult> StepResults { get; init; } = Array.Empty<BootstrapValidationResult>();

    public static BootstrapResult Success(IReadOnlyList<BootstrapValidationResult>? steps = null) => new()
    {
        IsSuccess = true,
        StepResults = steps ?? Array.Empty<BootstrapValidationResult>()
    };

    public static BootstrapResult Failure(string errorMessage, string? errorCode = null, IReadOnlyList<BootstrapValidationResult>? steps = null) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage,
        ErrorCode = errorCode,
        StepResults = steps ?? Array.Empty<BootstrapValidationResult>()
    };
}

/// <summary>
/// Runtime-состояние попытки bootstrap (для UI).
/// </summary>
public enum BootstrapAttemptState
{
    Idle,
    Editing,
    Validating,
    CheckingServer,
    CheckingRootToken,
    CheckingDeviceToken,
    Saving,
    Syncing,
    Completed,
    Failed
}
