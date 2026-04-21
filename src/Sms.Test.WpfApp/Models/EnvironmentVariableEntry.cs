using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Sms.Test.WpfApp.Models;

public sealed class EnvironmentVariableEntry : INotifyPropertyChanged
{
    private string _comment;
    private string _value;

    public EnvironmentVariableEntry(string name, string value, string comment)
    {
        Name = name;
        _value = value;
        OriginalValue = value;
        _comment = comment;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; }

    public string OriginalValue { get; private set; }

    public string Value
    {
        get => _value;
        set
        {
            var normalizedValue = value ?? string.Empty;
            if (string.Equals(_value, normalizedValue, StringComparison.Ordinal))
            {
                return;
            }

            _value = normalizedValue;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsDirty));
            Comment = IsDirty ? "Изменено" : "Без изменений";
        }
    }

    public string Comment
    {
        get => _comment;
        set
        {
            if (string.Equals(_comment, value, StringComparison.Ordinal))
            {
                return;
            }

            _comment = value;
            OnPropertyChanged();
        }
    }

    public bool IsDirty => !string.Equals(OriginalValue, _value, StringComparison.Ordinal);

    public void MarkSaved(string savedValue, string comment)
    {
        _value = savedValue;
        OriginalValue = savedValue;
        Comment = comment;
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsDirty));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
