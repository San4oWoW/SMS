namespace Sms.Test.Contracts.Results;

public sealed class OperationResult<T> : OperationResult
{
    private OperationResult(bool success, T? data, string errorMessage)
        : base(success, errorMessage)
    {
        Data = data;
    }

    public T? Data { get; }

    public static OperationResult<T> Ok(T data)
    {
        return new OperationResult<T>(true, data, string.Empty);
    }

    public new static OperationResult<T> Fail(string errorMessage)
    {
        return new OperationResult<T>(false, default, errorMessage);
    }
}
