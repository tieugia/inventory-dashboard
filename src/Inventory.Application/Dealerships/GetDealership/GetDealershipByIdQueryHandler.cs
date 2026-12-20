using Inventory.Application.Abstractions.Messaging;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Dealerships.GetDealership;

public sealed class GetDealershipByIdQueryHandler(
    IInventoryReadRepository inventoryReads,
    TimeProvider clock) : IQueryHandler<GetDealershipByIdQuery, DealershipResponse>
{
    public async Task<Result<DealershipResponse>> HandleAsync(
        GetDealershipByIdQuery query, CancellationToken cancellationToken)
    {
        var dealershipId = new DealershipId(query.DealershipId);
        var dealership = await inventoryReads.GetDealershipAsync(dealershipId, cancellationToken);
        return dealership is null
            ? DealershipErrors.NotFound(dealershipId)
            : DealershipMapper.ToResponse(dealership, clock);
    }
}
