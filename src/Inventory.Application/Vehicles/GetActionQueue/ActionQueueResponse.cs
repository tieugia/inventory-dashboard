namespace Inventory.Application.Vehicles.GetActionQueue;

/// <summary>
/// One page of the aging vehicles at a workflow stage, most urgent first, with how many vehicles sit at each stage.
/// </summary>
public sealed record ActionQueueResponse(
    string Stage,
    PagedResult<VehicleSummaryResponse> Vehicles,
    ActionQueueStageCounts Counts);

public sealed record ActionQueueStageCounts(int All, int NeedsAction, int Proposed, int Approved);
