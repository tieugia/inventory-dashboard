using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Dealerships.GetDealership;

public sealed record GetDealershipByIdQuery(int DealershipId) : IQuery<DealershipResponse>;
