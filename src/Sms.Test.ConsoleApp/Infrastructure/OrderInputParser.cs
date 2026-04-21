using System.Globalization;
using Sms.Test.Contracts.Models;

namespace Sms.Test.ConsoleApp.Infrastructure;

public static class OrderInputParser
{
    public static bool TryParse(
        string? input,
        IReadOnlyCollection<MenuItem> menuItems,
        out Order order,
        out string errorMessage)
    {
        order = new Order();
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(input))
        {
            errorMessage = "Строка заказа не должна быть пустой.";
            return false;
        }

        var duplicateArticles = menuItems
            .GroupBy(item => item.Article, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        if (duplicateArticles.Length > 0)
        {
            errorMessage = $"Меню содержит дублирующиеся артикулы: {string.Join(", ", duplicateArticles)}.";
            return false;
        }

        var menuByArticle = menuItems.ToDictionary(item => item.Article, StringComparer.OrdinalIgnoreCase);
        var aggregatedItems = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var token in input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = token.Split(':', 2, StringSplitOptions.TrimEntries);

            if (parts.Length != 2)
            {
                errorMessage = $"Некорректный фрагмент \"{token}\". Ожидается формат Код:Количество.";
                return false;
            }

            var article = NormalizeToken(parts[0]);
            var normalizedQuantity = NormalizeToken(parts[1]).Replace(',', '.');

            // Предположение: пользователь вводит именно артикул, потому что он выводится в консоль как "Код (артикул)".
            if (!menuByArticle.TryGetValue(article, out var menuItem))
            {
                errorMessage = $"Код {article} отсутствует в меню.";
                return false;
            }

            if (!decimal.TryParse(
                    normalizedQuantity,
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var quantity) ||
                quantity <= 0)
            {
                errorMessage = $"Количество для кода {article} должно быть числом больше нуля.";
                return false;
            }

            aggregatedItems[menuItem.Id] = aggregatedItems.TryGetValue(menuItem.Id, out var currentQuantity)
                ? currentQuantity + quantity
                : quantity;
        }

        if (aggregatedItems.Count == 0)
        {
            errorMessage = "Не удалось распознать ни одной позиции заказа.";
            return false;
        }

        foreach (var item in aggregatedItems)
        {
            order.AddItem(item.Key, item.Value);
        }

        return true;
    }

    private static string NormalizeToken(string value)
    {
        var filtered = value
            .Where(
                character =>
                {
                    var category = CharUnicodeInfo.GetUnicodeCategory(character);
                    return category is not UnicodeCategory.Control and not UnicodeCategory.Format;
                })
            .ToArray();

        return new string(filtered).Trim();
    }
}
