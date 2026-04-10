namespace WarehouseAIWorkstation.Shared.Results;

public sealed class Result<T> : Result
{
    private Result(bool isSuccess, T? value = default, string? error = null, string? errorCode = null)
        : base(isSuccess, error, errorCode)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(true, value);

    public static new Result<T> Failure(string error, string? errorCode = null) => new(false, default, error, errorCode);
}
