using Microsoft.Extensions.Configuration;
using Sms.Test.WpfApp.Configuration;

namespace Sms.Test.WpfApp.Infrastructure;

public static class AppConfigurationLoader
{
    public static WpfAppSettings Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        return configuration.Get<WpfAppSettings>()
            ?? throw new InvalidOperationException("WPF application settings are missing.");
    }
}
