using ContractMenuItem = Sms.Test.Contracts.Models.MenuItem;
using ContractOrderItem = Sms.Test.Contracts.Models.OrderItem;

namespace Sms.Test.MockServer.Data;

public sealed class MenuCatalog
{
    private static readonly IReadOnlyCollection<ContractMenuItem> MenuItems =
    [
        new ContractMenuItem
        {
            Id = "5979224",
            Article = "A1004292",
            Name = "Каша гречневая",
            Price = 50m,
            IsWeighted = false,
            FullPath = "ПРОИЗВОДСТВО\\Гарниры",
            Barcodes = ["57890975627974236429"],
        },
        new ContractMenuItem
        {
            Id = "9084246",
            Article = "A1004293",
            Name = "Конфеты Коровка",
            Price = 300m,
            IsWeighted = true,
            FullPath = "ДЕСЕРТЫ\\Развес",
            Barcodes = Array.Empty<string>(),
        },
    ];

    public IReadOnlyCollection<ContractMenuItem> GetMenu(bool withPrice)
    {
        return MenuItems
            .Select(
                item => new ContractMenuItem
                {
                    Id = item.Id,
                    Article = item.Article,
                    Name = item.Name,
                    Price = withPrice ? item.Price : 0,
                    IsWeighted = item.IsWeighted,
                    FullPath = item.FullPath,
                    Barcodes = item.Barcodes.ToArray(),
                })
            .ToArray();
    }

    public bool TryValidateOrder(IEnumerable<ContractOrderItem> orderItems, out string errorMessage)
    {
        foreach (var item in orderItems)
        {
            var menuItem = MenuItems.FirstOrDefault(menu => string.Equals(menu.Id, item.Id, StringComparison.Ordinal));
            if (menuItem is null)
            {
                errorMessage = $"Menu item {item.Id} was not found.";
                return false;
            }

            if (item.Quantity <= 0)
            {
                errorMessage = $"Quantity for item {item.Id} must be greater than zero.";
                return false;
            }
        }

        errorMessage = string.Empty;
        return true;
    }
}
