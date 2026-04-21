namespace Sms.Test.MockServer.Configuration;

public sealed class MockServerOptions
{
    public BasicAuthOptions BasicAuth { get; init; } = new();
}

public sealed class BasicAuthOptions
{
    public string Username { get; init; } = "demo";

    public string Password { get; init; } = "demo";
}
