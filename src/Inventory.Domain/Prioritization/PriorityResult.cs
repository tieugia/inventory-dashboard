namespace Inventory.Domain.Prioritization;

public enum PriorityReasonKind
{
    Age,
    Margin,
    SlowModel,
    NoAction,
}

public sealed record PriorityReason(PriorityReasonKind Kind, int Points);

public sealed record PriorityResult(int Score, IReadOnlyList<PriorityReason> Reasons);
