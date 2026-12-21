namespace Inventory.Domain.Prioritization;

/// <summary>
/// The numbers behind the suggestions and the priority score, as one versioned set. A suggestion carries the
/// version it was made with, and an action keeps it, so the audit trail can answer "which rules suggested this?".
/// Change a number, change the version.
/// </summary>
public sealed record InventoryPolicy(
    string Version,
    decimal SlowDaysSupply,
    decimal BaseReduction,
    decimal StepReduction,
    int StepDays,
    decimal MaxReduction,
    int RetailHorizonDays,
    int AgeWeight,
    int MarginWeight,
    int SupplyWeight,
    int NoActionWeight,
    decimal SupplyCeilingDays)
{
    /// <summary>The policy every dealership starts with.</summary>
    public static readonly InventoryPolicy Default = new(
        Version: "2026-12.1",
        ActionRecommender.SlowDaysSupply,
        ActionRecommender.BaseReduction,
        ActionRecommender.StepReduction,
        ActionRecommender.StepDays,
        ActionRecommender.MaxReduction,
        ActionRecommender.RetailHorizonDays,
        PriorityScorer.AgeWeight,
        PriorityScorer.MarginWeight,
        PriorityScorer.SupplyWeight,
        PriorityScorer.NoActionWeight,
        PriorityScorer.SupplyCeilingDays);
}

/// <summary>What the system suggested for a vehicle at the moment an action was proposed.</summary>
public sealed record ActionSuggestion(Actions.ActionType Type, SharedKernel.Money? TargetPrice, string PolicyVersion);
