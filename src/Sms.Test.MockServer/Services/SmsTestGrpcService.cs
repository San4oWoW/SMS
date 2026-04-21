using Google.Protobuf.WellKnownTypes;
using Sms.Test.MockServer.Data;
using ContractOrderItem = Sms.Test.Contracts.Models.OrderItem;
using GrpcContracts = global::Sms.Test;

namespace Sms.Test.MockServer.Services;

public sealed class SmsTestGrpcService : GrpcContracts.SmsTestService.SmsTestServiceBase
{
    private readonly MenuCatalog _catalog;

    public SmsTestGrpcService(MenuCatalog catalog)
    {
        _catalog = catalog;
    }

    public override Task<GrpcContracts.GetMenuResponse> GetMenu(BoolValue request, Grpc.Core.ServerCallContext context)
    {
        var menuItems = _catalog.GetMenu(request.Value);
        var response = new GrpcContracts.GetMenuResponse
        {
            Success = true,
            ErrorMessage = string.Empty,
        };

        response.MenuItems.AddRange(
            menuItems
                .Select(
                    item => new GrpcContracts.MenuItem
                    {
                        Id = item.Id,
                        Article = item.Article,
                        Name = item.Name,
                        Price = Convert.ToDouble(item.Price),
                        IsWeighted = item.IsWeighted,
                        FullPath = item.FullPath,
                    }));

        foreach (var menuItem in response.MenuItems)
        {
            var sourceItem = menuItems.First(item => item.Id == menuItem.Id);
            menuItem.Barcodes.AddRange(sourceItem.Barcodes);
        }

        return Task.FromResult(response);
    }

    public override Task<GrpcContracts.SendOrderResponse> SendOrder(GrpcContracts.Order request, Grpc.Core.ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Id))
        {
            return Task.FromResult(
                new GrpcContracts.SendOrderResponse
                {
                    Success = false,
                    ErrorMessage = "OrderId is required.",
                });
        }

        var orderItems = request.OrderItems
            .Select(
                item => new ContractOrderItem
                {
                    Id = item.Id,
                    Quantity = Convert.ToDecimal(item.Quantity),
                })
            .ToArray();

        if (orderItems.Length == 0)
        {
            return Task.FromResult(
                new GrpcContracts.SendOrderResponse
                {
                    Success = false,
                    ErrorMessage = "Order must contain at least one item.",
                });
        }

        if (!_catalog.TryValidateOrder(orderItems, out var errorMessage))
        {
            return Task.FromResult(
                new GrpcContracts.SendOrderResponse
                {
                    Success = false,
                    ErrorMessage = errorMessage,
                });
        }

        return Task.FromResult(
            new GrpcContracts.SendOrderResponse
            {
                Success = true,
                ErrorMessage = string.Empty,
            });
    }
}
