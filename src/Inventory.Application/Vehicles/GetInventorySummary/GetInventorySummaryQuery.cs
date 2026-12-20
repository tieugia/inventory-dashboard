using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Vehicles.GetInventorySummary;

public sealed record GetInventorySummaryQuery(int DealershipId) : IQuery<InventorySummaryResponse>;
