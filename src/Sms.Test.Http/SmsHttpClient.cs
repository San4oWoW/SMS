using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Sms.Test.Contracts.Abstractions;
using Sms.Test.Contracts.Models;
using Sms.Test.Contracts.Results;
using Sms.Test.Http.Configuration;
using Sms.Test.Http.Dtos;

namespace Sms.Test.Http;

public sealed class SmsHttpClient : ISmsClient, IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _httpClient;
    private readonly string _endpoint;

    public SmsHttpClient(SmsHttpClientOptions options, HttpMessageHandler? httpMessageHandler = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new ArgumentException("Base URL must be provided.", nameof(options));
        }

        if (string.IsNullOrWhiteSpace(options.Endpoint))
        {
            throw new ArgumentException("Endpoint must be provided.", nameof(options));
        }

        _endpoint = options.Endpoint;
        _httpClient = new HttpClient(
            httpMessageHandler ?? CreateDefaultHandler(options.BaseUrl),
            disposeHandler: true)
        {
            BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute),
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds <= 0 ? 30 : options.TimeoutSeconds),
        };

        var credentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{options.Username}:{options.Password}"));

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
    }

    public async Task<OperationResult<IReadOnlyCollection<MenuItem>>> GetMenuAsync(
        bool withPrice = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                _endpoint,
                new GetMenuRequest
                {
                    CommandParameters = new GetMenuParameters
                    {
                        WithPrice = withPrice,
                    },
                },
                SerializerOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return OperationResult<IReadOnlyCollection<MenuItem>>.Fail(
                    $"HTTP request failed with status code {(int)response.StatusCode}.");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<CommandResponse<MenuData>>(
                responseStream,
                SerializerOptions,
                cancellationToken);

            if (payload is null)
            {
                return OperationResult<IReadOnlyCollection<MenuItem>>.Fail("Server returned an empty response.");
            }

            if (!payload.Success)
            {
                return OperationResult<IReadOnlyCollection<MenuItem>>.Fail(payload.ErrorMessage);
            }

            if (payload.Data is null)
            {
                return OperationResult<IReadOnlyCollection<MenuItem>>.Fail("Server response does not contain menu data.");
            }

            var menuItems = payload.Data.MenuItems
                .Select(
                    item => new MenuItem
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

            return OperationResult<IReadOnlyCollection<MenuItem>>.Ok(menuItems);
        }
        catch (Exception exception)
        {
            return OperationResult<IReadOnlyCollection<MenuItem>>.Fail(exception.Message);
        }
    }

    public async Task<OperationResult> SendOrderAsync(
        Order order,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (order.Items.Count == 0)
        {
            return OperationResult.Fail("Order must contain at least one item.");
        }

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                _endpoint,
                new SendOrderRequest
                {
                    CommandParameters = new SendOrderParameters
                    {
                        OrderId = order.Id,
                        MenuItems = order.Items
                            .Select(
                                item => new SendOrderMenuItemDto
                                {
                                    Id = item.Id,
                                    Quantity = item.Quantity.ToString(CultureInfo.InvariantCulture),
                                })
                            .ToArray(),
                    },
                },
                SerializerOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return OperationResult.Fail($"HTTP request failed with status code {(int)response.StatusCode}.");
            }

            await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<CommandResponse<object>>(
                responseStream,
                SerializerOptions,
                cancellationToken);

            if (payload is null)
            {
                return OperationResult.Fail("Server returned an empty response.");
            }

            return payload.Success
                ? OperationResult.Ok()
                : OperationResult.Fail(payload.ErrorMessage);
        }
        catch (Exception exception)
        {
            return OperationResult.Fail(exception.Message);
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static HttpMessageHandler CreateDefaultHandler(string baseUrl)
    {
        var baseUri = new Uri(baseUrl, UriKind.Absolute);
        return new HttpClientHandler
        {
            // Локальный тестовый стенд не должен ходить через системный proxy, иначе loopback-запросы
            // в некоторых средах превращаются в 502 еще до попадания на mock server.
            UseProxy = !baseUri.IsLoopback,
        };
    }
}
