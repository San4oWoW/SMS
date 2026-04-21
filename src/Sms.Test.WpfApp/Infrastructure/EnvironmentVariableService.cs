using System.Runtime.InteropServices;
using Sms.Test.WpfApp.Configuration;
using Sms.Test.WpfApp.Models;

namespace Sms.Test.WpfApp.Infrastructure;

public sealed class EnvironmentVariableService
{
    private const uint SmtoAbortIfHung = 0x0002;
    private const uint WmSettingChange = 0x001A;
    private static readonly IntPtr HwndBroadcast = new(0xffff);

    private readonly Dictionary<string, string> _defaultValues;
    private readonly FileLogger _logger;
    private readonly EnvironmentVariableTarget _target;
    private readonly string[] _variableNames;

    public EnvironmentVariableService(WpfAppSettings settings, FileLogger logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
        _variableNames = settings.EnvironmentVariables.Names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        _defaultValues = new Dictionary<string, string>(
            settings.EnvironmentVariables.DefaultValues,
            StringComparer.OrdinalIgnoreCase);

        if (_variableNames.Length == 0)
        {
            throw new InvalidOperationException("At least one environment variable name must be configured.");
        }

        // Предположение: используем User по умолчанию, чтобы не требовать административные права,
        // но при этом сохранить значения между перезапусками ОС и сделать их доступными другим приложениям текущего пользователя.
        _target = ResolveTarget(settings.EnvironmentVariables.Target);
    }

    public IReadOnlyCollection<EnvironmentVariableEntry> LoadEntries()
    {
        var entries = new List<EnvironmentVariableEntry>(_variableNames.Length);
        var initializedAny = false;

        foreach (var variableName in _variableNames)
        {
            var currentValue = Environment.GetEnvironmentVariable(variableName, _target);
            var comment = "Прочитано из среды";

            if (currentValue is null)
            {
                currentValue = _defaultValues.TryGetValue(variableName, out var defaultValue)
                    ? defaultValue ?? string.Empty
                    : string.Empty;

                Environment.SetEnvironmentVariable(variableName, currentValue, _target);
                initializedAny = true;
                comment = "Инициализировано значением по умолчанию";
                _logger.LogInfo(
                    $"Переменная {variableName} была создана со значением по умолчанию. Длина значения: {currentValue.Length}.");
            }

            entries.Add(new EnvironmentVariableEntry(variableName, currentValue, comment));
        }

        if (initializedAny)
        {
            BroadcastEnvironmentChange();
        }

        return entries;
    }

    public int SaveChanges(IEnumerable<EnvironmentVariableEntry> entries)
    {
        var changedCount = 0;

        foreach (var entry in entries)
        {
            var currentValue = Environment.GetEnvironmentVariable(entry.Name, _target) ?? string.Empty;
            var newValue = entry.Value ?? string.Empty;

            if (string.Equals(currentValue, newValue, StringComparison.Ordinal))
            {
                entry.MarkSaved(currentValue, "Без изменений");
                continue;
            }

            Environment.SetEnvironmentVariable(entry.Name, newValue, _target);
            entry.MarkSaved(newValue, "Сохранено");
            changedCount++;

            _logger.LogInfo(
                $"Переменная {entry.Name} изменена. Старое значение: {currentValue.Length} символов, новое значение: {newValue.Length} символов.");
        }

        if (changedCount > 0)
        {
            BroadcastEnvironmentChange();
        }

        return changedCount;
    }

    private static EnvironmentVariableTarget ResolveTarget(string? configuredTarget)
    {
        return configuredTarget?.Trim().ToLowerInvariant() switch
        {
            "machine" => EnvironmentVariableTarget.Machine,
            "process" => EnvironmentVariableTarget.Process,
            _ => EnvironmentVariableTarget.User,
        };
    }

    private static void BroadcastEnvironmentChange()
    {
        SendMessageTimeout(
            HwndBroadcast,
            WmSettingChange,
            UIntPtr.Zero,
            "Environment",
            SmtoAbortIfHung,
            5000,
            out _);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd,
        uint msg,
        UIntPtr wParam,
        string lParam,
        uint flags,
        uint timeout,
        out UIntPtr result);
}
