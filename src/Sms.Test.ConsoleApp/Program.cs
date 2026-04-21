using System.Text;
using Sms.Test.ConsoleApp.Infrastructure;
using Sms.Test.Contracts.Models;
using Sms.Test.Http;

namespace Sms.Test.ConsoleApp;

public static class Program
{
    public static async Task<int> Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        try
        {
            var settings = AppConfigurationLoader.Load();
            using var logScope = ConsoleLogScope.Create(settings.Logging.Directory);

            Console.WriteLine($"Лог-файл: {logScope.LogFilePath}");
            Console.WriteLine("Инициализация базы данных...");

            var repository = new PostgresMenuRepository(settings.Database.ConnectionString);
            await repository.EnsureStorageAsync();

            using var client = new SmsHttpClient(settings.HttpClient);
            var menuResult = await client.GetMenuAsync(withPrice: true);

            if (!menuResult.Success || menuResult.Data is null)
            {
                Console.WriteLine(string.IsNullOrWhiteSpace(menuResult.ErrorMessage)
                    ? "Сервер вернул ошибку без описания."
                    : menuResult.ErrorMessage);

                return 1;
            }

            var menuItems = menuResult.Data
                .OrderBy(item => item.Name, StringComparer.CurrentCulture)
                .ToArray();

            await repository.UpsertMenuItemsAsync(menuItems);

            Console.WriteLine("Полученные блюда:");
            foreach (var menuItem in menuItems)
            {
                Console.WriteLine($"{menuItem.Name} – {menuItem.Article} – {menuItem.Price:0.###}");
            }

            if (menuItems.Length == 0)
            {
                Console.WriteLine("Меню пустое. Формирование заказа невозможно.");
                return 1;
            }

            var order = ReadOrder(menuItems);
            var sendOrderResult = await client.SendOrderAsync(order);

            Console.WriteLine(sendOrderResult.Success
                ? "УСПЕХ"
                : string.IsNullOrWhiteSpace(sendOrderResult.ErrorMessage)
                    ? "Сервер вернул ошибку без описания."
                    : sendOrderResult.ErrorMessage);

            return sendOrderResult.Success ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Непредвиденная ошибка: {exception.Message}");
            return 1;
        }
    }

    private static Order ReadOrder(IReadOnlyCollection<MenuItem> menuItems)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("Введите позиции заказа в формате Код1:Количество1;Код2:Количество2;...");
            var input = Console.ReadLine();

            if (OrderInputParser.TryParse(input, menuItems, out var order, out var errorMessage))
            {
                return order;
            }

            Console.WriteLine(errorMessage);
        }
    }
}
