using Sms.Test.Contracts.Models;
using Sms.Test.Contracts.Results;

namespace Sms.Test.Contracts.Abstractions;

public interface ISmsClient
{
    Task<OperationResult<IReadOnlyCollection<MenuItem>>> GetMenuAsync(
        bool withPrice = true,
        CancellationToken cancellationToken = default);

    Task<OperationResult> SendOrderAsync(
        Order order,
        CancellationToken cancellationToken = default);
}
