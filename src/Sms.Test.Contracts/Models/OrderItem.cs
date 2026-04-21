namespace Sms.Test.Contracts.Models;

public sealed class OrderItem
{
    public string Id { get; init; } = string.Empty;

    public decimal Quantity { get; init; }
}
