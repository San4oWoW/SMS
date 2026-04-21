using Microsoft.Extensions.Configuration;
using Sms.Test.ConsoleApp.Configuration;

namespace Sms.Test.ConsoleApp.Infrastructure;

public static class AppConfigurationLoader
{
    public static ConsoleAppSettings Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var settings = configuration.Get<ConsoleAppSettings>()
            ?? throw new InvalidOperationException("Console application settings are missing.");

        if (string.IsNullOrWhiteSpace(settings.Database.ConnectionString))
        {
            throw new InvalidOperationException("Database connection string is missing.");
        }

        return settings;
    }
}
