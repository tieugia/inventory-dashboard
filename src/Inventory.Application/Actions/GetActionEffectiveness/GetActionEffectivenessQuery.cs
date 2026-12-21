using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Actions.GetActionEffectiveness;

public sealed record GetActionEffectivenessQuery(int DealershipId) : IQuery<ActionEffectivenessResponse>;

/// <param name="PolicyVersion">The rule set the dealership's suggestions are made with today.</param>
public sealed record ActionEffectivenessResponse(
    int DealershipId,
    string PolicyVersion,
    SuggestionAdherence Suggestions,
    IReadOnlyList<ActionTypeEffectiveness> ByType);
