using Sms.Test.Contracts.Models;

namespace Sms.Test.Contracts.Tests;

public sealed class OrderTests
{
    [Fact]
    public void Constructor_CreatesNonEmptyIdentifier_WhenDefaultConstructorIsUsed()
    {
        var order = new Order();

        Assert.False(string.IsNullOrWhiteSpace(order.Id));
    }

    [Fact]
    public void AddItem_AddsItem_WhenArgumentsAreValid()
    {
        var order = new Order("order-1");

        order.AddItem("5979224", 1.25m);

        var item = Assert.Single(order.Items);
        Assert.Equal("5979224", item.Id);
        Assert.Equal(1.25m, item.Quantity);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void AddItem_Throws_WhenMenuItemIdentifierIsEmpty(string menuItemId)
    {
        var order = new Order("order-1");

        var exception = Assert.Throws<ArgumentException>(() => order.AddItem(menuItemId, 1m));

        Assert.Contains("menuItemId", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddItem_Throws_WhenQuantityIsNotPositive(decimal quantity)
    {
        var order = new Order("order-1");

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => order.AddItem("5979224", quantity));

        Assert.Equal("quantity", exception.ParamName);
    }
}
