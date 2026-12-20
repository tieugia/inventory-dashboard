using Inventory.Application.Abstractions.Messaging;

namespace Inventory.Application.Vehicles.GetVehicle;

public sealed record GetVehicleByIdQuery(int VehicleId) : IQuery<VehicleDetailResponse>;
