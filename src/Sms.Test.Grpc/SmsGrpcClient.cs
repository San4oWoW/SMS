using Google.Protobuf.WellKnownTypes;
using Grpc.Net.Client;
using Sms.Test.Contracts.Abstractions;
using Sms.Test.Contracts.Results;
using Sms.Test.Grpc.Configuration;
using ContractMenuItem = Sms.Test.Contracts.Models.MenuItem;
using ContractOrder = Sms.Test.Contracts.Models.Order;
using GrpcContracts = global::Sms.Test;

namespace Sms.Test.Grpc;

public sealed class SmsGrpcClient : ISmsClient, IDisposable
{
    private readonly GrpcChannel _channel;
    private readonly GrpcContracts.SmsTestService.SmsTestServiceClient _client;

    public SmsGrpcClient(SmsGrpcClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.Address))
        {
            throw new ArgumentException("gRPC server address must be provided.", nameof(options));
        }

        _channel = GrpcChannel.ForAddress(options.Address);
        _client = new GrpcContracts.SmsTestService.SmsTestServiceClient(_channel);
    }

    public async Task<OperationResult<IReadOnlyCollection<ContractMenuItem>>> GetMenuAsync(
        bool withPrice = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _client.GetMenuAsync(
                new BoolValue
                {
                    Value = withPrice,
                },
                cancellationToken: cancellationToken);

            if (!response.Success)
            {
                return OperationResult<IReadOnlyCollection<ContractMenuItem>>.Fail(response.ErrorMessage);
            }

            var menuItems = response.MenuItems
                .Select(
                    item => new ContractMenuItem
                    {
                        Id = item.Id,
                        Article = item.Article,
                        Name = item.Name,
                        Price = Convert.ToDecimal(item.Price),
                        IsWeighted = item.IsWeighted,
                        FullPath = item.FullPath,
                        Barcodes = item.Barcodes.ToArray(),
                })
                .ToArray();

            return OperationResult<IReadOnlyCollection<ContractMenuItem>>.Ok(menuItems);
        }
        catch (Exception exception)
        {
            return OperationResult<IReadOnlyCollection<ContractMenuItem>>.Fail(exception.Message);
        }
    }

    public async Task<OperationResult> SendOrderAsync(
        ContractOrder order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Items.Count == 0)
        {
            return OperationResult.Fail("Order must contain at least one item.");
        }

        try
        {
            var request = new GrpcContracts.Order
            {
                Id = order.Id,
            };

            request.OrderItems.AddRange(
                order.Items.Select(
                    item => new GrpcContracts.OrderItem
                    {
                        Id = item.Id,
                        Quantity = Convert.ToDouble(item.Quantity),
                    }));

            var response = await _client.SendOrderAsync(request, cancellationToken: cancellationToken);

            return response.Success
                ? OperationResult.Ok()
                : OperationResult.Fail(response.ErrorMessage);
        }
        catch (Exception exception)
        {
            return OperationResult.Fail(exception.Message);
        }
    }

    public void Dispose()
    {
        _channel.Dispose();
    }
}
