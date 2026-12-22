namespace Inventory.Domain.Prioritization;

/// <summary>
/// The numbers behind the suggestions, the priority score and the daily cost, as one versioned set. A suggestion
/// carries the version it was made with, and an action keeps it, so the audit trail can answer "which rules
/// suggested this?". This is the only place the numbers are written down: every rule takes a policy, so none can
/// fall back to a number of its own. Change a number, change the version.
/// </summary>
/// <param name="SlowDaysSupply">A model is slow above this many days of supply; a transfer must leave the receiver below it.</param>
/// <param name="BaseReduction">The first price cut once a vehicle is aging.</param>
/// <param name="StepReduction">The price ladder: every <paramref name="StepDays"/> days, this share of the list price more. Also the daily price erosion.</param>
/// <param name="MaxReduction">The largest price cut ever suggested.</param>
/// <param name="RetailHorizonDays">Wholesale when the margin left is gone within this many days at the daily cost.</param>
/// <param name="SupplyCeilingDays">Days of supply that earn the full supply points.</param>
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
        SlowDaysSupply: 90m,
        BaseReduction: 0.03m,
        StepReduction: 0.01m,
        StepDays: 15,
        MaxReduction: 0.10m,
        RetailHorizonDays: 30,
        AgeWeight: 40,
        MarginWeight: 30,
        SupplyWeight: 20,
        NoActionWeight: 10,
        SupplyCeilingDays: 180m);
}

/// <summary>What the system suggested for a vehicle at the moment an action was proposed.</summary>
public sealed record ActionSuggestion(Actions.ActionType Type, SharedKernel.Money? TargetPrice, string PolicyVersion);
