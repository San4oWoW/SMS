namespace Sms.Test.WpfApp.Configuration;

public sealed class WpfAppSettings
{
    public EnvironmentVariableOptions EnvironmentVariables { get; init; } = new();

    public LoggingOptions Logging { get; init; } = new();
}
