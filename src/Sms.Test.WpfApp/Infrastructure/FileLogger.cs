using System.IO;
using System.Text;

namespace Sms.Test.WpfApp.Infrastructure;

public sealed class FileLogger
{
    private readonly object _syncRoot = new();

    private FileLogger(string filePath)
    {
        FilePath = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
    }

    public string FilePath { get; }

    public static FileLogger Create(string filePrefix, string? directory)
    {
        var resolvedDirectory = string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(AppContext.BaseDirectory, "logs")
            : Path.IsPathRooted(directory)
                ? directory
                : Path.Combine(AppContext.BaseDirectory, directory);

        var filePath = Path.Combine(
            resolvedDirectory,
            $"{filePrefix}-{DateTime.Now:yyyyMMdd}.log");

        return new FileLogger(filePath);
    }

    public void LogInfo(string message)
    {
        Write("INFO", message);
    }

    public void LogError(string message)
    {
        Write("ERROR", message);
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";

        lock (_syncRoot)
        {
            File.AppendAllText(FilePath, line, new UTF8Encoding(false));
        }
    }
}
