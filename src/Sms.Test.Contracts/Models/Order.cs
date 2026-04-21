namespace Sms.Test.Contracts.Models;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Order()
        : this(Guid.NewGuid().ToString())
    {
    }

    public Order(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Order identifier cannot be empty.", nameof(id));
        }

        Id = id;
    }

    public string Id { get; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public void AddItem(string menuItemId, decimal quantity)
    {
        if (string.IsNullOrWhiteSpace(menuItemId))
        {
            throw new ArgumentException("Menu item identifier cannot be empty.", nameof(menuItemId));
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity must be greater than zero.");
        }

        _items.Add(new OrderItem
        {
            Id = menuItemId,
            Quantity = quantity,
        });
    }
}
