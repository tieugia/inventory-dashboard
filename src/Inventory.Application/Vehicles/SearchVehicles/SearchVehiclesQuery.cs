using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Vehicles.SearchVehicles;

public sealed record SearchVehiclesQuery(
    int DealershipId,
    string? Make = null,
    string? Model = null,
    int? MinAge = null,
    int? MaxAge = null,
    string? AgeBucket = null,
    bool? Aging = null,
    string? Status = null,
    string? Sort = null,
    int? Page = null,
    int? PageSize = null) : IQuery<PagedResult<VehicleSummaryResponse>>;
