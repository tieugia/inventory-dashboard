using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Vehicles.Insights;

public sealed record TransferOption(int DealershipId, string DealershipName, decimal? DaysSupply, int SoldLast90Days);

public sealed class ModelStatsIndex
{
    public const int WindowDays = 90;

    private readonly Dictionary<DealershipModelKey, ModelSalesStats> _statsByKey;
    private readonly IReadOnlyDictionary<DealershipId, Dealership> _dealershipsById;

    public ModelStatsIndex(IEnumerable<ModelSalesStats> stats, IEnumerable<Dealership> dealerships)
    {
        _statsByKey = stats.ToDictionary(item => DealershipModelKey.Create(item.DealershipId, item.Make, item.Model));
        _dealershipsById = dealerships.ToDictionary(dealership => dealership.Id);
    }

    public ModelSalesStats? Get(DealershipId dealershipId, string make, string model) =>
        _statsByKey.GetValueOrDefault(DealershipModelKey.Create(dealershipId, make, model));

    public decimal? DaysSupply(DealershipId dealershipId, string make, string model)
    {
        var modelStats = Get(dealershipId, make, model);
        return modelStats is null ? null : Aging.DaysSupply(modelStats.InStock, modelStats.SoldInWindow, WindowDays);
    }

    public TransferOption? BestElsewhere(DealershipId dealershipId, string make, string model)
    {
        var normalizedMake = NormalizeKey(make);
        var normalizedModel = NormalizeKey(model);

        return _statsByKey.Values
            .Where(stats => stats.DealershipId != dealershipId
                            && NormalizeKey(stats.Make) == normalizedMake
                            && NormalizeKey(stats.Model) == normalizedModel)
            .Select(stats => new ModelSupplyCandidate(stats, Aging.DaysSupply(stats.InStock, stats.SoldInWindow, WindowDays)))
            .Where(candidate => candidate.DaysSupply is not null && _dealershipsById.ContainsKey(candidate.Stats.DealershipId))
            .OrderBy(candidate => candidate.DaysSupply)
            .Select(candidate => new TransferOption(
                candidate.Stats.DealershipId.Value,
                _dealershipsById[candidate.Stats.DealershipId].Name,
                candidate.DaysSupply,
                candidate.Stats.SoldInWindow))
            .FirstOrDefault();
    }

    private static string NormalizeKey(string text) => text.Trim().ToUpperInvariant();

    private readonly record struct DealershipModelKey(DealershipId DealershipId, string Make, string Model)
    {
        public static DealershipModelKey Create(DealershipId dealershipId, string make, string model) =>
            new(dealershipId, NormalizeKey(make), NormalizeKey(model));
    }

    private sealed record ModelSupplyCandidate(ModelSalesStats Stats, decimal? DaysSupply);
}
