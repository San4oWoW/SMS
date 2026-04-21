namespace Sms.Test.MockServer.Dtos;

internal sealed class HttpCommandEnvelope
{
    public string Command { get; init; } = string.Empty;
}

internal sealed class HttpGetMenuRequest
{
    public string Command { get; init; } = string.Empty;

    public HttpGetMenuParameters? CommandParameters { get; init; }
}

internal sealed class HttpGetMenuParameters
{
    public bool WithPrice { get; init; }
}

internal sealed class HttpSendOrderRequest
{
    public string Command { get; init; } = string.Empty;

    public HttpSendOrderParameters? CommandParameters { get; init; }
}

internal sealed class HttpSendOrderParameters
{
    public string OrderId { get; init; } = string.Empty;

    public IReadOnlyCollection<HttpOrderItemDto> MenuItems { get; init; } = Array.Empty<HttpOrderItemDto>();
}

internal sealed class HttpOrderItemDto
{
    public string Id { get; init; } = string.Empty;

    public string Quantity { get; init; } = string.Empty;
}

internal sealed class HttpMenuData
{
    public IReadOnlyCollection<HttpMenuItemDto> MenuItems { get; init; } = Array.Empty<HttpMenuItemDto>();
}

internal sealed class HttpMenuItemDto
{
    public string Id { get; init; } = string.Empty;

    public string Article { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public bool IsWeighted { get; init; }

    public string FullPath { get; init; } = string.Empty;

    public IReadOnlyCollection<string> Barcodes { get; init; } = Array.Empty<string>();
}

internal sealed class HttpCommandResponse
{
    public string Command { get; init; } = string.Empty;

    public bool Success { get; init; }

    public string ErrorMessage { get; init; } = string.Empty;

    public object? Data { get; init; }

    public static HttpCommandResponse Ok(string command, object? data = null)
    {
        return new HttpCommandResponse
        {
            Command = command,
            Success = true,
            ErrorMessage = string.Empty,
            Data = data,
        };
    }

    public static HttpCommandResponse Fail(string errorMessage)
    {
        return new HttpCommandResponse
        {
            Command = string.Empty,
            Success = false,
            ErrorMessage = errorMessage,
            Data = null,
        };
    }
}
