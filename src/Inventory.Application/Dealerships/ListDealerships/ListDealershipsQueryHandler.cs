using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Dealerships.ListDealerships;

public sealed class ListDealershipsQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<ListDealershipsQuery, IReadOnlyList<DealershipResponse>>
{
    public async Task<Result<IReadOnlyList<DealershipResponse>>> HandleAsync(
        ListDealershipsQuery query, CancellationToken cancellationToken)
    {
        var allDealerships = await inventoryReads.ListDealershipsAsync(cancellationToken);
        IReadOnlyList<DealershipResponse> responses = allDealerships
            .Select(dealership => DealershipMapper.ToResponse(dealership, clock))
            .ToList();
        return Result.Success(responses);
    }
}
