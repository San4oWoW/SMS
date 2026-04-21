using System.Text;

namespace Sms.Test.ConsoleApp.Infrastructure;

public sealed class ConsoleLogScope : IDisposable
{
    private readonly TextWriter _originalError;
    private readonly TextWriter _originalOut;
    private readonly StreamWriter _fileWriter;
    private readonly TeeTextWriter _teeError;
    private readonly TeeTextWriter _teeOut;

    private ConsoleLogScope(string logFilePath)
    {
        LogFilePath = logFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);

        _originalOut = Console.Out;
        _originalError = Console.Error;
        _fileWriter = new StreamWriter(
            new FileStream(logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
            new UTF8Encoding(false))
        {
            AutoFlush = true,
        };

        _teeOut = new TeeTextWriter(_originalOut, _fileWriter);
        _teeError = new TeeTextWriter(_originalError, _fileWriter);

        Console.SetOut(_teeOut);
        Console.SetError(_teeError);
    }

    public string LogFilePath { get; }

    public static ConsoleLogScope Create(string? directory)
    {
        var resolvedDirectory = string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(AppContext.BaseDirectory, "logs")
            : Path.IsPathRooted(directory)
                ? directory
                : Path.Combine(AppContext.BaseDirectory, directory);

        var logFilePath = Path.Combine(
            resolvedDirectory,
            $"test-sms-console-app-{DateTime.Now:yyyyMMdd}.log");

        return new ConsoleLogScope(logFilePath);
    }

    public void Dispose()
    {
        Console.SetOut(_originalOut);
        Console.SetError(_originalError);
        _teeOut.Flush();
        _teeError.Flush();
        _fileWriter.Dispose();
    }
}
