using Sms.Test.Http.Configuration;

namespace Sms.Test.ConsoleApp.Configuration;

public sealed class ConsoleAppSettings
{
    public DatabaseOptions Database { get; init; } = new();

    public SmsHttpClientOptions HttpClient { get; init; } = new();

    public LoggingOptions Logging { get; init; } = new();
}
