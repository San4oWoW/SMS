using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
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
        SizeChanged += OnSizeChanged;
    }

    public ObservableCollection<EnvironmentVariableEntry> Variables { get; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateAdaptiveLayout();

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

            StatusTextBlock.Text = $"Загружено переменных: {Variables.Count}.";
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

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateAdaptiveLayout();
    }

    private void UpdateAdaptiveLayout()
    {
        if (!IsInitialized)
        {
            return;
        }

        var compactMode = ActualWidth < 920;

        if (compactMode)
        {
            ActionColumnDefinition.Width = new GridLength(0);

            Grid.SetRow(TableHostBorder, 0);
            Grid.SetColumn(TableHostBorder, 0);
            Grid.SetColumnSpan(TableHostBorder, 2);

            Grid.SetRow(ActionsBorder, 1);
            Grid.SetColumn(ActionsBorder, 0);
            Grid.SetColumnSpan(ActionsBorder, 2);
            ActionsBorder.Margin = new Thickness(0, 16, 0, 0);
            ActionsBorder.MinWidth = 0;
            ActionsBorder.HorizontalAlignment = HorizontalAlignment.Left;

            SaveButton.HorizontalAlignment = HorizontalAlignment.Left;
            CloseButton.HorizontalAlignment = HorizontalAlignment.Left;
            SaveButton.Width = 150;
            CloseButton.Width = 150;
            SaveButton.Margin = new Thickness(0, 0, 0, 12);
            CloseButton.Margin = new Thickness(0);

            Grid.SetRow(StatusTextBlock, 2);

            if (ContentGrid.RowDefinitions.Count < 3)
            {
                ContentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
        }
        else
        {
            ActionColumnDefinition.Width = new GridLength(170);

            Grid.SetRow(TableHostBorder, 0);
            Grid.SetColumn(TableHostBorder, 0);
            Grid.SetColumnSpan(TableHostBorder, 1);

            Grid.SetRow(ActionsBorder, 0);
            Grid.SetColumn(ActionsBorder, 1);
            Grid.SetColumnSpan(ActionsBorder, 1);
            ActionsBorder.Margin = new Thickness(20, 0, 0, 0);
            ActionsBorder.MinWidth = 170;
            ActionsBorder.HorizontalAlignment = HorizontalAlignment.Stretch;

            SaveButton.HorizontalAlignment = HorizontalAlignment.Center;
            CloseButton.HorizontalAlignment = HorizontalAlignment.Center;
            SaveButton.Width = 150;
            CloseButton.Width = 150;
            SaveButton.Margin = new Thickness(0, 0, 0, 12);
            CloseButton.Margin = new Thickness(0);

            Grid.SetRow(StatusTextBlock, 1);

            while (ContentGrid.RowDefinitions.Count > 2)
            {
                ContentGrid.RowDefinitions.RemoveAt(ContentGrid.RowDefinitions.Count - 1);
            }
        }
    }
}
