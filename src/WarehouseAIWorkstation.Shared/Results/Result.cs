namespace WarehouseAIWorkstation.Shared.Results;

public class Result
{
    protected Result(bool isSuccess, string? error = null, string? errorCode = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        ErrorCode = errorCode;
    }

    public bool IsSuccess { get; }

    public string? Error { get; }

    public string? ErrorCode { get; }

    public static Result Success() => new(true);

    public static Result Failure(string error, string? errorCode = null) => new(false, error, errorCode);
}
