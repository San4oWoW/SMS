using System.Collections.ObjectModel;
using System.Windows;
using Sms.Test.WpfApp.Infrastructure;
using Sms.Test.WpfApp.Models;

namespace Sms.Test.WpfApp;

public partial class MainWindow : Window
{
    private FileLogger? _logger;
    private EnvironmentVariableService? _service;

    public MainWindow()
    {
        InitializeComponent();
        Variables = [];
        DataContext = this;
        Loaded += OnLoaded;
    }

    public ObservableCollection<EnvironmentVariableEntry> Variables { get; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_service is not null)
        {
            return;
        }

        try
        {
            var settings = AppConfigurationLoader.Load();
            _logger = FileLogger.Create("test-sms-wpf-app", settings.Logging.Directory);
            _service = new EnvironmentVariableService(settings, _logger);

            Variables.Clear();
            foreach (var entry in _service.LoadEntries())
            {
                Variables.Add(entry);
            }

            StatusTextBlock.Text = $"Загружено переменных: {Variables.Count}. Лог: {_logger.FilePath}";
        }
        catch (Exception exception)
        {
            var fallbackLogger = FileLogger.Create("test-sms-wpf-app", "logs");
            fallbackLogger.LogError($"Ошибка инициализации приложения: {exception}");

            MessageBox.Show(
                this,
                $"Не удалось инициализировать приложение.{Environment.NewLine}{exception.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Close();
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (_service is null || _logger is null)
        {
            return;
        }

        try
        {
            var changedCount = _service.SaveChanges(Variables);
            StatusTextBlock.Text = changedCount == 0
                ? "Изменений нет."
                : $"Сохранено изменений: {changedCount}.";
        }
        catch (Exception exception)
        {
            _logger.LogError($"Ошибка сохранения переменных: {exception}");

            MessageBox.Show(
                this,
                $"Не удалось сохранить изменения.{Environment.NewLine}{exception.Message}",
                "Ошибка сохранения",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
