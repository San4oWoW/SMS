namespace Sms.Test.Http.Configuration;

public sealed class SmsHttpClientOptions
{
    public string BaseUrl { get; init; } = string.Empty;

    public string Endpoint { get; init; } = string.Empty;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public int TimeoutSeconds { get; init; } = 30;
}
