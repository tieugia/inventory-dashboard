using Inventory.Domain.Vehicles;

namespace Inventory.Domain.Actions;

/// <summary>One logged action with what later happened to its vehicle.</summary>
/// <param name="ClosedAt">When the action last changed; for a done action, the moment it was done.</param>
public sealed record ActionOutcome(
    ActionType Type,
    ActionStatus Status,
    ActionType? SuggestedType,
    DateTimeOffset ClosedAt,
    VehicleStatus VehicleStatus,
    DateOnly? SoldOn);

/// <param name="SoldAfterDone">Done actions whose vehicle was then sold at retail.</param>
/// <param name="AverageDaysToSale">Average days from done to that sale. Null until one has sold.</param>
public sealed record ActionTypeEffectiveness(
    ActionType Type,
    int Logged,
    int Open,
    int Done,
    int Cancelled,
    int SoldAfterDone,
    decimal? AverageDaysToSale);

/// <param name="WithSuggestion">Actions logged while the system had a suggestion for the vehicle.</param>
/// <param name="Followed">Of those, the ones of the suggested type.</param>
public sealed record SuggestionAdherence(int WithSuggestion, int Followed, decimal? FollowRate);

public sealed record ActionEffectivenessSummary(
    SuggestionAdherence Suggestions,
    IReadOnlyList<ActionTypeEffectiveness> ByType);

/// <summary>
/// Whether the actions work: how often managers take the suggested kind of action, and how soon a vehicle sells
/// once an action is done. It describes what happened; it does not prove the action caused the sale.
/// </summary>
public static class ActionEffectiveness
{
    public static ActionEffectivenessSummary Summarize(IReadOnlyCollection<ActionOutcome> outcomes, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var withSuggestion = outcomes.Where(outcome => outcome.SuggestedType is not null).ToList();
        var followed = withSuggestion.Count(outcome => outcome.SuggestedType == outcome.Type);

        var byType = Enum.GetValues<ActionType>()
            .Select(type =>
            {
                var ofType = outcomes.Where(outcome => outcome.Type == type).ToList();
                var daysToSale = ofType
                    .Where(outcome => outcome is { Status: ActionStatus.Done, VehicleStatus: VehicleStatus.Sold, SoldOn: not null })
                    .Select(outcome => DaysFromDoneToSale(outcome, timeZone))
                    .ToList();

                return new ActionTypeEffectiveness(
                    type,
                    Logged: ofType.Count,
                    Open: ofType.Count(outcome => ActionWorkflow.IsOpen(outcome.Status)),
                    Done: ofType.Count(outcome => outcome.Status == ActionStatus.Done),
                    Cancelled: ofType.Count(outcome => outcome.Status == ActionStatus.Cancelled),
                    SoldAfterDone: daysToSale.Count,
                    AverageDaysToSale: daysToSale.Count == 0 ? null : Math.Round((decimal)daysToSale.Average(), 1));
            })
            .ToList();

        return new ActionEffectivenessSummary(
            new SuggestionAdherence(
                withSuggestion.Count,
                followed,
                withSuggestion.Count == 0 ? null : Math.Round((decimal)followed / withSuggestion.Count, 4)),
            byType);
    }

    private static int DaysFromDoneToSale(ActionOutcome outcome, TimeZoneInfo timeZone)
    {
        var doneOn = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(outcome.ClosedAt, timeZone).DateTime);
        return Math.Max(0, outcome.SoldOn!.Value.DayNumber - doneOn.DayNumber);
    }
}
