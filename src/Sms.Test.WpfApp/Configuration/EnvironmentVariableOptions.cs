namespace Sms.Test.WpfApp.Configuration;

public sealed class EnvironmentVariableOptions
{
    public string[] Names { get; init; } = [];

    public Dictionary<string, string> DefaultValues { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public string Target { get; init; } = "User";
}
