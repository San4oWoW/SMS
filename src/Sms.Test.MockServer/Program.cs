using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Sms.Test.MockServer.Configuration;
using Sms.Test.MockServer.Data;
using Sms.Test.MockServer.Dtos;
using Sms.Test.MockServer.Services;
using ContractOrderItem = Sms.Test.Contracts.Models.OrderItem;

var serializerOptions = new JsonSerializerOptions
{
    PropertyNameCaseInsensitive = true,
};

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(
    options =>
    {
        options.ListenLocalhost(
            5000,
            listenOptions => listenOptions.Protocols = HttpProtocols.Http1);
        options.ListenLocalhost(
            5002,
            listenOptions => listenOptions.Protocols = HttpProtocols.Http2);
    });

builder.Services.Configure<MockServerOptions>(builder.Configuration.GetSection("MockServer"));
builder.Services.AddGrpc();
builder.Services.AddSingleton<MenuCatalog>();

var app = builder.Build();

app.MapGet(
    "/",
    () => Results.Ok(
        new
        {
            HttpEndpoint = "POST http://localhost:5000/api/sms",
            GrpcEndpoint = "http://localhost:5002",
        }));

app.MapPost(
    "/api/sms",
    async (HttpContext context, MenuCatalog catalog, IOptions<MockServerOptions> options) =>
    {
        if (!IsAuthorized(context.Request.Headers.Authorization, options.Value.BasicAuth))
        {
            return Results.Unauthorized();
        }

        string requestBody;
        using (var reader = new StreamReader(context.Request.Body, Encoding.UTF8))
        {
            requestBody = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(requestBody))
        {
            return Results.Json(HttpCommandResponse.Fail("Request body is empty."), statusCode: (int)HttpStatusCode.OK);
        }

        try
        {
            var envelope = JsonSerializer.Deserialize<HttpCommandEnvelope>(
                requestBody,
                serializerOptions);

            if (envelope is null || string.IsNullOrWhiteSpace(envelope.Command))
            {
                return Results.Json(HttpCommandResponse.Fail("Command is missing."), statusCode: (int)HttpStatusCode.OK);
            }

            return envelope.Command switch
            {
                "GetMenu" => HandleGetMenu(requestBody, catalog, serializerOptions),
                "SendOrder" => HandleSendOrder(requestBody, catalog, serializerOptions),
                _ => Results.Json(
                    HttpCommandResponse.Fail($"Unsupported command: {envelope.Command}."),
                    statusCode: (int)HttpStatusCode.OK),
            };
        }
        catch (JsonException exception)
        {
            return Results.Json(
                HttpCommandResponse.Fail($"Invalid JSON payload: {exception.Message}"),
                statusCode: (int)HttpStatusCode.OK);
        }
    });

app.MapGrpcService<SmsTestGrpcService>();

app.Run();

static IResult HandleGetMenu(string requestBody, MenuCatalog catalog, JsonSerializerOptions serializerOptions)
{
    var request = JsonSerializer.Deserialize<HttpGetMenuRequest>(requestBody, serializerOptions);
    if (request?.CommandParameters is null)
    {
        return Results.Json(
            HttpCommandResponse.Fail("CommandParameters are required for GetMenu."),
            statusCode: (int)HttpStatusCode.OK);
    }

    var menuItems = catalog.GetMenu(request.CommandParameters.WithPrice)
        .Select(
            item => new HttpMenuItemDto
            {
                Id = item.Id,
                Article = item.Article,
                Name = item.Name,
                Price = item.Price,
                IsWeighted = item.IsWeighted,
                FullPath = item.FullPath,
                Barcodes = item.Barcodes.ToArray(),
            })
        .ToArray();

    return Results.Json(
        HttpCommandResponse.Ok(
            "GetMenu",
            new HttpMenuData
            {
                MenuItems = menuItems,
            }),
        statusCode: (int)HttpStatusCode.OK);
}

static IResult HandleSendOrder(string requestBody, MenuCatalog catalog, JsonSerializerOptions serializerOptions)
{
    var request = JsonSerializer.Deserialize<HttpSendOrderRequest>(requestBody, serializerOptions);
    if (request?.CommandParameters is null)
    {
        return Results.Json(
            HttpCommandResponse.Fail("CommandParameters are required for SendOrder."),
            statusCode: (int)HttpStatusCode.OK);
    }

    if (string.IsNullOrWhiteSpace(request.CommandParameters.OrderId))
    {
        return Results.Json(HttpCommandResponse.Fail("OrderId is required."), statusCode: (int)HttpStatusCode.OK);
    }

    if (request.CommandParameters.MenuItems.Count == 0)
    {
        return Results.Json(HttpCommandResponse.Fail("Order must contain at least one item."), statusCode: (int)HttpStatusCode.OK);
    }

    var orderItems = new List<ContractOrderItem>(request.CommandParameters.MenuItems.Count);
    foreach (var item in request.CommandParameters.MenuItems)
    {
        if (string.IsNullOrWhiteSpace(item.Id))
        {
            return Results.Json(HttpCommandResponse.Fail("Menu item Id is required."), statusCode: (int)HttpStatusCode.OK);
        }

        if (!decimal.TryParse(item.Quantity, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var quantity))
        {
            return Results.Json(
                HttpCommandResponse.Fail($"Invalid quantity '{item.Quantity}' for item {item.Id}."),
                statusCode: (int)HttpStatusCode.OK);
        }

        orderItems.Add(
            new ContractOrderItem
            {
                Id = item.Id,
                Quantity = quantity,
            });
    }

    if (!catalog.TryValidateOrder(orderItems, out var errorMessage))
    {
        return Results.Json(HttpCommandResponse.Fail(errorMessage), statusCode: (int)HttpStatusCode.OK);
    }

    return Results.Json(HttpCommandResponse.Ok("SendOrder"), statusCode: (int)HttpStatusCode.OK);
}

static bool IsAuthorized(string? authorizationHeader, BasicAuthOptions options)
{
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return false;
    }

    if (!AuthenticationHeaderValue.TryParse(authorizationHeader, out var header) ||
        !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
        string.IsNullOrWhiteSpace(header.Parameter))
    {
        return false;
    }

    try
    {
        var rawCredentials = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter));
        var separatorIndex = rawCredentials.IndexOf(':');
        if (separatorIndex < 0)
        {
            return false;
        }

        var username = rawCredentials[..separatorIndex];
        var password = rawCredentials[(separatorIndex + 1)..];

        return string.Equals(username, options.Username, StringComparison.Ordinal) &&
               string.Equals(password, options.Password, StringComparison.Ordinal);
    }
    catch (FormatException)
    {
        return false;
    }
}
