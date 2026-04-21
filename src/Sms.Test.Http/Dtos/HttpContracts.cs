using System.Text.Json.Serialization;

namespace Sms.Test.Http.Dtos;

internal sealed class CommandResponse<TData>
{
    public string Command { get; init; } = string.Empty;

    public bool Success { get; init; }

    public string ErrorMessage { get; init; } = string.Empty;

    public TData? Data { get; init; }
}

internal sealed class MenuData
{
    public IReadOnlyCollection<MenuItemDto> MenuItems { get; init; } = Array.Empty<MenuItemDto>();
}

internal sealed class MenuItemDto
{
    public string Id { get; init; } = string.Empty;

    public string Article { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public bool IsWeighted { get; init; }

    public string FullPath { get; init; } = string.Empty;

    public IReadOnlyCollection<string> Barcodes { get; init; } = Array.Empty<string>();
}

internal sealed class GetMenuRequest
{
    public string Command { get; init; } = "GetMenu";

    public GetMenuParameters CommandParameters { get; init; } = new();
}

internal sealed class GetMenuParameters
{
    public bool WithPrice { get; init; }
}

internal sealed class SendOrderRequest
{
    public string Command { get; init; } = "SendOrder";

    public SendOrderParameters CommandParameters { get; init; } = new();
}

internal sealed class SendOrderParameters
{
    public string OrderId { get; init; } = string.Empty;

    public IReadOnlyCollection<SendOrderMenuItemDto> MenuItems { get; init; } = Array.Empty<SendOrderMenuItemDto>();
}

internal sealed class SendOrderMenuItemDto
{
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("Quantity")]
    public string Quantity { get; init; } = string.Empty;
}
