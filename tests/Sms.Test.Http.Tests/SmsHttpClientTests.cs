using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Sms.Test.Contracts.Models;
using Sms.Test.Http;
using Sms.Test.Http.Configuration;

namespace Sms.Test.Http.Tests;

public sealed class SmsHttpClientTests
{
    [Fact]
    public async Task GetMenuAsync_ReturnsMappedItems_WhenServerRespondsWithSuccess()
    {
        var handler = new StubHttpMessageHandler(
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "Command": "GetMenu",
                      "Success": true,
                      "ErrorMessage": "",
                      "Data": {
                        "MenuItems": [
                          {
                            "Id": "5979224",
                            "Article": "A1004292",
                            "Name": "Каша гречневая",
                            "Price": 50,
                            "IsWeighted": false,
                            "FullPath": "ПРОИЗВОДСТВО\\Гарниры",
                            "Barcodes": ["57890975627974236429"]
                          }
                        ]
                      }
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"),
            });

        using var client = CreateClient(handler);

        var result = await client.GetMenuAsync();

        Assert.True(result.Success);
        var menuItems = Assert.IsAssignableFrom<IReadOnlyCollection<MenuItem>>(result.Data);
        var menuItem = Assert.Single(menuItems);
        Assert.Equal("5979224", menuItem.Id);
        Assert.Equal("A1004292", menuItem.Article);
        Assert.Equal("Каша гречневая", menuItem.Name);
        Assert.Equal(50m, menuItem.Price);
        Assert.False(menuItem.IsWeighted);
        Assert.Equal("ПРОИЗВОДСТВО\\Гарниры", menuItem.FullPath);
        Assert.Equal(["57890975627974236429"], menuItem.Barcodes);

        var request = Assert.IsType<HttpRequestMessage>(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("https://example.test/api/sms"), request.RequestUri);
        Assert.Equal("Basic", request.Headers.Authorization?.Scheme);
        Assert.Equal(
            Convert.ToBase64String(Encoding.UTF8.GetBytes("demo-user:demo-password")),
            request.Headers.Authorization?.Parameter);

        var requestBody = await request.Content!.ReadAsStringAsync();
        Assert.Contains("\"Command\":\"GetMenu\"", requestBody);
        Assert.Contains("\"WithPrice\":true", requestBody);
    }

    [Fact]
    public async Task GetMenuAsync_ReturnsFailure_WhenServerPayloadContainsBusinessError()
    {
        var handler = new StubHttpMessageHandler(
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "Command": "GetMenu",
                      "Success": false,
                      "ErrorMessage": "Menu is temporarily unavailable",
                      "Data": null
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"),
            });

        using var client = CreateClient(handler);

        var result = await client.GetMenuAsync();

        Assert.False(result.Success);
        Assert.Equal("Menu is temporarily unavailable", result.ErrorMessage);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task SendOrderAsync_SerializesQuantitiesUsingInvariantCulture()
    {
        var handler = new StubHttpMessageHandler(
            _ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
                    {
                      "Command": "SendOrder",
                      "Success": true,
                      "ErrorMessage": ""
                    }
                    """,
                    Encoding.UTF8,
                    "application/json"),
            });

        using var client = CreateClient(handler);
        var order = new Order("order-1");
        order.AddItem("5979224", 1m);
        order.AddItem("9084246", 0.408m);

        var result = await client.SendOrderAsync(order);

        Assert.True(result.Success);
        var requestBody = await handler.LastRequest!.Content!.ReadAsStringAsync();
        Assert.Contains("\"OrderId\":\"order-1\"", requestBody);
        Assert.Contains("\"Id\":\"5979224\"", requestBody);
        Assert.Contains("\"Quantity\":\"1\"", requestBody);
        Assert.Contains("\"Id\":\"9084246\"", requestBody);
        Assert.Contains("\"Quantity\":\"0.408\"", requestBody);
    }

    [Fact]
    public async Task SendOrderAsync_ReturnsFailure_WhenOrderIsEmpty()
    {
        using var client = CreateClient(new StubHttpMessageHandler(_ => throw new InvalidOperationException("No call expected.")));

        var result = await client.SendOrderAsync(new Order("empty-order"));

        Assert.False(result.Success);
        Assert.Equal("Order must contain at least one item.", result.ErrorMessage);
    }

    private static SmsHttpClient CreateClient(StubHttpMessageHandler handler)
    {
        return new SmsHttpClient(
            new SmsHttpClientOptions
            {
                BaseUrl = "https://example.test/",
                Endpoint = "api/sms",
                Username = "demo-user",
                Password = "demo-password",
                TimeoutSeconds = 15,
            },
            handler);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(_responseFactory(request));
        }
    }
}
