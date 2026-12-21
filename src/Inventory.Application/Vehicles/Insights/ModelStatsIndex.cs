using Inventory.Application.Abstractions.Persistence;

namespace Inventory.Application.Vehicles.Insights;

/// <param name="DaysSupply">Days of supply at the target dealership today.</param>
/// <param name="DaysSupplyAfterTransfer">Days of supply there once this unit and the units already heading there arrive.</param>
public sealed record TransferOption(
    int DealershipId, string DealershipName, decimal? DaysSupply, int SoldLast90Days, decimal? DaysSupplyAfterTransfer);

public sealed class ModelStatsIndex
{
    public const int WindowDays = 90;

    private readonly Dictionary<DealershipModelKey, ModelSalesStats> _statsByKey;
    private readonly IReadOnlyDictionary<DealershipId, Dealership> _dealershipsById;
    private readonly Dictionary<DealershipModelKey, int> _reservedUnits = [];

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

    /// <summary>
    /// The other dealership that would have the lowest days of supply for this model after taking one more unit.
    /// Units with an open transfer there, and units reserved with <see cref="ReserveTransferSlot"/>, count as arrived.
    /// </summary>
    public TransferOption? BestElsewhere(DealershipId dealershipId, string make, string model)
    {
        var normalizedMake = NormalizeKey(make);
        var normalizedModel = NormalizeKey(model);

        return _statsByKey
            .Where(entry => entry.Key.DealershipId != dealershipId
                            && entry.Key.Make == normalizedMake
                            && entry.Key.Model == normalizedModel
                            && _dealershipsById.ContainsKey(entry.Key.DealershipId))
            .Select(entry => new ModelSupplyCandidate(
                entry.Value,
                Aging.DaysSupply(entry.Value.InStock, entry.Value.SoldInWindow, WindowDays),
                Aging.DaysSupply(UnitsAfterTransfer(entry.Key, entry.Value), entry.Value.SoldInWindow, WindowDays)))
            .Where(candidate => candidate.DaysSupplyAfterTransfer is not null)
            .OrderBy(candidate => candidate.DaysSupplyAfterTransfer)
            .ThenBy(candidate => candidate.Stats.DealershipId.Value)
            .Select(candidate => new TransferOption(
                candidate.Stats.DealershipId.Value,
                _dealershipsById[candidate.Stats.DealershipId].Name,
                candidate.DaysSupply,
                candidate.Stats.SoldInWindow,
                candidate.DaysSupplyAfterTransfer))
            .FirstOrDefault();
    }

    /// <summary>Counts one more unit of the model as heading to the dealership, so the next vehicle sees less room there.</summary>
    public void ReserveTransferSlot(DealershipId targetDealershipId, string make, string model)
    {
        var key = DealershipModelKey.Create(targetDealershipId, make, model);
        _reservedUnits[key] = _reservedUnits.GetValueOrDefault(key) + 1;
    }

    private int UnitsAfterTransfer(DealershipModelKey key, ModelSalesStats stats) =>
        stats.InStock + stats.InboundTransfers + _reservedUnits.GetValueOrDefault(key) + 1;

    private static string NormalizeKey(string text) => text.Trim().ToUpperInvariant();

    private readonly record struct DealershipModelKey(DealershipId DealershipId, string Make, string Model)
    {
        public static DealershipModelKey Create(DealershipId dealershipId, string make, string model) =>
            new(dealershipId, NormalizeKey(make), NormalizeKey(model));
    }

    private sealed record ModelSupplyCandidate(ModelSalesStats Stats, decimal? DaysSupply, decimal? DaysSupplyAfterTransfer);
}
