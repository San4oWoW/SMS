namespace Sms.Test.Contracts.Results;

public class OperationResult
{
    protected OperationResult(bool success, string errorMessage)
    {
        Success = success;
        ErrorMessage = errorMessage;
    }

    public bool Success { get; }

    public string ErrorMessage { get; }

    public static OperationResult Ok()
    {
        return new OperationResult(true, string.Empty);
    }

    public static OperationResult Fail(string errorMessage)
    {
        return new OperationResult(false, errorMessage);
    }
}
