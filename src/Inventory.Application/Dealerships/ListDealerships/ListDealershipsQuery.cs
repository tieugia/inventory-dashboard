using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Dealerships.ListDealerships;

public sealed record ListDealershipsQuery : IQuery<IReadOnlyList<DealershipResponse>>;
