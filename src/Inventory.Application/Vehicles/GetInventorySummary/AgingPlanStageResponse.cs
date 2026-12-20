namespace Inventory.Application.Vehicles.GetInventorySummary;

public sealed record AgingPlanStageResponse(string Stage, int Units, decimal DailyHoldingCost)
{
    public const string NoPlan = "no_plan";
    public const string Proposed = "proposed";
    public const string Approved = "approved";
}
