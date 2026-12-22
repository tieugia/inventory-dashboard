using System.Reflection;
using Inventory.Application.Abstractions.Persistence;

namespace Inventory.UnitTests.TestDoubles;

internal sealed class InMemoryStore
    : IDealershipRepository,
      IVehicleRepository,
      IActionRepository,
      IActionReadRepository,
      IInventoryReadRepository,
      IUnitOfWork
{
    public List<Dealership> Dealers { get; } = [];
    public List<Vehicle> Vehicles { get; } = [];
    public List<VehicleAction> Actions { get; } = [];
    public List<ActionEvent> Events { get; } = [];

    private readonly List<VehicleAction> _pendingAdds = [];
    private readonly List<(VehicleAction Tracked, int LoadedVersion)> _trackedActions = [];

    public bool LoseNextCreateRace { get; set; }
    public bool LoseNextUpdateRace { get; set; }

    Task<Dealership?> IDealershipRepository.GetByIdAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        Task.FromResult(Dealers.SingleOrDefault(dealership => dealership.Id == dealershipId));

    Task<bool> IDealershipRepository.ExistsAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        Task.FromResult(Dealers.Any(dealership => dealership.Id == dealershipId));

    Task<Vehicle?> IVehicleRepository.GetByIdAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        Task.FromResult(Vehicles.SingleOrDefault(vehicle => vehicle.Id == vehicleId));

    Task<bool> IVehicleRepository.ExistsAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        Task.FromResult(Vehicles.Any(vehicle => vehicle.Id == vehicleId));

    Task<ActionId?> IVehicleRepository.GetOpenActionIdAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        Task.FromResult(Actions.FirstOrDefault(action => action.VehicleId == vehicleId && action.IsOpen)?.Id);

    Task<VehicleAction?> IActionRepository.GetByIdAsync(ActionId actionId, CancellationToken cancellationToken)
    {
        var action = Actions.SingleOrDefault(existing => existing.Id == actionId);
        if (action is null) return Task.FromResult<VehicleAction?>(null);

        _trackedActions.Add((action, action.Version));
        return Task.FromResult<VehicleAction?>(action);
    }

    void IActionRepository.Add(VehicleAction action) => _pendingAdds.Add(action);

    Task<VehicleAction?> IActionReadRepository.GetByIdAsync(ActionId actionId, CancellationToken cancellationToken) =>
        Task.FromResult(Actions.SingleOrDefault(action => action.Id == actionId));

    Task<IReadOnlyList<VehicleAction>> IActionReadRepository.ListByVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VehicleAction>>(Actions.Where(action => action.VehicleId == vehicleId).ToList());

    Task<IReadOnlyList<ActionOutcome>> IActionReadRepository.ListOutcomesAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ActionOutcome>>(
            (from action in Actions
             join vehicle in Vehicles.Where(vehicle => vehicle.DealershipId == dealershipId) on action.VehicleId equals vehicle.Id
             select new ActionOutcome(action.Type, action.Status, action.SuggestedType, action.UpdatedAt, vehicle.Status, vehicle.SoldOn))
            .ToList());

    Task<IReadOnlyList<ActionEvent>> IActionReadRepository.ListEventsAsync(ActionId actionId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ActionEvent>>(Events.Where(auditEvent => auditEvent.ActionId == actionId).ToList());

    Task<IReadOnlyList<Dealership>> IInventoryReadRepository.ListDealershipsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Dealership>>(Dealers);

    Task<Dealership?> IInventoryReadRepository.GetDealershipAsync(DealershipId dealershipId, CancellationToken cancellationToken) =>
        Task.FromResult(Dealers.SingleOrDefault(dealership => dealership.Id == dealershipId));

    Task<VehicleSearchPage> IInventoryReadRepository.SearchVehiclesAsync(
        VehicleFilter filter, StoredSort sort, int offset, int limit, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    Task<IReadOnlyList<VehicleRecord>> IInventoryReadRepository.ListVehiclesAsync(
        VehicleFilter filter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VehicleRecord>>(
            Vehicles.Where(vehicle => vehicle.DealershipId == filter.DealershipId).Select(BuildRecord).ToList());

    Task<VehicleRecord?> IInventoryReadRepository.GetVehicleAsync(VehicleId vehicleId, CancellationToken cancellationToken) =>
        Task.FromResult(Vehicles.SingleOrDefault(vehicle => vehicle.Id == vehicleId) is { } vehicle ? BuildRecord(vehicle) : null);

    Task<IReadOnlyList<ModelSalesStats>> IInventoryReadRepository.GetModelStatsAsync(
        DateOnly soldOnOrAfter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ModelSalesStats>>([]);

    public Task<SaveChangesResult> SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (LoseNextUpdateRace && _trackedActions.Count > 0)
        {
            LoseNextUpdateRace = false;
            var (tracked, _) = _trackedActions[^1];
            SetProperty(tracked, nameof(VehicleAction.Status), ActionStatus.Proposed);
            SetProperty(tracked, nameof(VehicleAction.Version), tracked.Version);
            _trackedActions.Clear();
            return Task.FromResult(SaveChangesResult.ConcurrencyConflict);
        }

        foreach (var pending in _pendingAdds)
        {
            if (LoseNextCreateRace || Actions.Any(existing => existing.VehicleId == pending.VehicleId && existing.IsOpen))
            {
                LoseNextCreateRace = false;
                _pendingAdds.Clear();
                return Task.FromResult(SaveChangesResult.OpenActionConflict);
            }

            SetProperty(pending, nameof(VehicleAction.Id), new ActionId(Actions.Count + 1));
            Actions.Add(pending);
            foreach (var evt in pending.Events)
            {
                SetProperty(evt, nameof(ActionEvent.Id), new ActionEventId(Events.Count + 1));
                SetProperty(evt, nameof(ActionEvent.ActionId), pending.Id);
                Events.Add(evt);
            }
        }
        _pendingAdds.Clear();

        foreach (var (tracked, _) in _trackedActions)
        {
            foreach (var evt in tracked.Events.Where(e => !Events.Contains(e)))
            {
                SetProperty(evt, nameof(ActionEvent.Id), new ActionEventId(Events.Count + 1));
                SetProperty(evt, nameof(ActionEvent.ActionId), tracked.Id);
                Events.Add(evt);
            }
        }
        _trackedActions.Clear();

        return Task.FromResult(SaveChangesResult.Saved);
    }

    private VehicleRecord BuildRecord(Vehicle vehicle) => new(
        vehicle,
        Actions.FirstOrDefault(action => action.VehicleId == vehicle.Id && action.IsOpen) is { } openAction
            ? new OpenActionRef(openAction.Id, openAction.Type, openAction.Status, openAction.Version, openAction.CreatedBy)
            : null);

    private static void SetProperty<TTarget, TValue>(TTarget target, string propertyName, TValue value)
    {
        var prop = typeof(TTarget).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        prop.SetValue(target, value);
    }
}
