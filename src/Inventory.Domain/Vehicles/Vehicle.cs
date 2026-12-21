using Inventory.Domain.Dealerships;
using Inventory.SharedKernel;

namespace Inventory.Domain.Vehicles;

public sealed class Vehicle : Entity
{
    private Vehicle() { }

    public VehicleId Id { get; private set; }
    public Vin Vin { get; private set; } = null!;
    public DealershipId DealershipId { get; private set; }
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public string? Trim { get; private set; }
    public DateOnly StockedOn { get; private set; }
    public Money CostPrice { get; private set; }
    public Money ListPrice { get; private set; }
    public VehicleStatus Status { get; private set; } = VehicleStatus.InStock;
    public DateOnly? SoldOn { get; private set; }

    public static Vehicle Create(
        Vin vin,
        DealershipId dealershipId,
        string make,
        string model,
        int year,
        DateOnly stockedOn,
        Money costPrice,
        Money listPrice,
        string? trim = null,
        VehicleStatus status = VehicleStatus.InStock,
        DateOnly? soldOn = null,
        VehicleId id = default) => new()
    {
        Id = id,
        Vin = vin,
        DealershipId = dealershipId,
        Make = make,
        Model = model,
        Year = year,
        Trim = trim,
        StockedOn = stockedOn,
        CostPrice = costPrice,
        ListPrice = listPrice,
        Status = status,
        SoldOn = soldOn,
    };

    public int AgeDays(DateOnly today)
    {
        var endDate = Status != VehicleStatus.InStock && SoldOn is { } soldOn ? soldOn : today;
        return Aging.AgeDays(StockedOn, endDate);
    }

    public bool IsAging(Dealership dealership, DateOnly today) =>
        Status == VehicleStatus.InStock && dealership.IsVehicleAging(AgeDays(today));

    public Result ReduceListPrice(Money newPrice)
    {
        if (newPrice.Amount <= 0m)
            return Error.Validation("targetPrice", "Must be greater than 0.");
        if (newPrice >= ListPrice)
            return VehicleErrors.TargetPriceNotBelowList(ListPrice);

        ListPrice = newPrice;
        return Result.Success();
    }

    public Result MarkSold(DateOnly soldOn)
    {
        if (Status != VehicleStatus.InStock)
            return VehicleErrors.NotInStock(Id);

        if (soldOn < StockedOn)
            return Error.Validation("soldOn", $"Must be on or after the stocked date {StockedOn:yyyy-MM-dd}.");

        Status = VehicleStatus.Sold;
        SoldOn = soldOn;
        return Result.Success();
    }

    public Result MarkWholesaled(DateOnly wholesaledOn)
    {
        if (Status != VehicleStatus.InStock)
            return VehicleErrors.NotInStock(Id);

        Status = VehicleStatus.Wholesaled;
        SoldOn = wholesaledOn < StockedOn ? StockedOn : wholesaledOn;
        return Result.Success();
    }

    public Result TransferTo(DealershipId targetDealershipId)
    {
        if (Status != VehicleStatus.InStock)
            return VehicleErrors.NotInStock(Id);
        if (targetDealershipId == DealershipId)
            return DealershipErrors.TargetSameAsCurrent;

        DealershipId = targetDealershipId;
        return Result.Success();
    }
}
