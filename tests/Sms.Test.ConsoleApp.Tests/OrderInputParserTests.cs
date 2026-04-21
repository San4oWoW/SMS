using Sms.Test.ConsoleApp.Infrastructure;
using Sms.Test.Contracts.Models;

namespace Sms.Test.ConsoleApp.Tests;

public sealed class OrderInputParserTests
{
    [Fact]
    public void TryParse_ReturnsOrder_WhenInputIsValid()
    {
        var menuItems = CreateMenuItems();

        var success = OrderInputParser.TryParse(
            "A1004292:1;A1004293:0.408",
            menuItems,
            out var order,
            out var errorMessage);

        Assert.True(success);
        Assert.Equal(string.Empty, errorMessage);
        Assert.Equal(2, order.Items.Count);
        Assert.Contains(order.Items, item => item.Id == "5979224" && item.Quantity == 1m);
        Assert.Contains(order.Items, item => item.Id == "9084246" && item.Quantity == 0.408m);
    }

    [Fact]
    public void TryParse_AggregatesRepeatedArticles()
    {
        var menuItems = CreateMenuItems();

        var success = OrderInputParser.TryParse(
            "A1004292:1;A1004292:2.5",
            menuItems,
            out var order,
            out _);

        Assert.True(success);
        var item = Assert.Single(order.Items);
        Assert.Equal("5979224", item.Id);
        Assert.Equal(3.5m, item.Quantity);
    }

    [Fact]
    public void TryParse_ReturnsFailure_WhenArticleDoesNotExist()
    {
        var success = OrderInputParser.TryParse(
            "UNKNOWN:1",
            CreateMenuItems(),
            out _,
            out var errorMessage);

        Assert.False(success);
        Assert.Contains("UNKNOWN", errorMessage);
    }

    [Fact]
    public void TryParse_ReturnsFailure_WhenQuantityIsNotPositive()
    {
        var success = OrderInputParser.TryParse(
            "A1004292:0",
            CreateMenuItems(),
            out _,
            out var errorMessage);

        Assert.False(success);
        Assert.Contains("A1004292", errorMessage);
    }

    [Fact]
    public void TryParse_ReturnsFailure_WhenMenuContainsDuplicateArticles()
    {
        var menuItems = new[]
        {
            new MenuItem { Id = "1", Article = "A1004292", Name = "One" },
            new MenuItem { Id = "2", Article = "A1004292", Name = "Two" },
        };

        var success = OrderInputParser.TryParse(
            "A1004292:1",
            menuItems,
            out _,
            out var errorMessage);

        Assert.False(success);
        Assert.Contains("A1004292", errorMessage);
    }

    [Fact]
    public void TryParse_ReturnsFailure_WhenTokenFormatIsInvalid()
    {
        var success = OrderInputParser.TryParse(
            "A1004292=1",
            CreateMenuItems(),
            out _,
            out var errorMessage);

        Assert.False(success);
        Assert.Contains("A1004292=1", errorMessage);
    }

    private static IReadOnlyCollection<MenuItem> CreateMenuItems()
    {
        return
        [
            new MenuItem
            {
                Id = "5979224",
                Article = "A1004292",
                Name = "Каша гречневая",
                Price = 50m,
            },
            new MenuItem
            {
                Id = "9084246",
                Article = "A1004293",
                Name = "Конфеты Коровка",
                Price = 300m,
                IsWeighted = true,
            },
        ];
    }
}
