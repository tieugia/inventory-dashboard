using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Inventory.Infrastructure.Database.Configurations;

internal static class EnumValueConverters
{
    public static readonly ValueConverter<VehicleStatus, string> VehicleStatus = new(
        status => ToDatabaseValue(status),
        value => ParseVehicleStatus(value));

    public static readonly ValueConverter<ActionStatus, string> ActionStatus = new(
        status => ToDatabaseValue(status),
        value => ParseActionStatus(value));

    public static readonly ValueConverter<ActionStatus?, string?> NullableActionStatus = new(
        status => status == null ? null : ToDatabaseValue(status.Value),
        value => value == null ? null : ParseActionStatus(value));

    public static readonly ValueConverter<ActionType, string> ActionType = new(
        actionType => ToDatabaseValue(actionType),
        value => ParseActionType(value));

    public static string ToDatabaseValue(VehicleStatus status) =>
        status switch
        {
            Domain.Vehicles.VehicleStatus.InStock => "in_stock",
            Domain.Vehicles.VehicleStatus.Sold => "sold",
            Domain.Vehicles.VehicleStatus.Wholesaled => "wholesaled",
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };

    public static string ToDatabaseValue(ActionStatus status) => status switch
    {
        Domain.Actions.ActionStatus.Proposed => "proposed",
        Domain.Actions.ActionStatus.Approved => "approved",
        Domain.Actions.ActionStatus.Done => "done",
        Domain.Actions.ActionStatus.Cancelled => "cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    public static string ToDatabaseValue(ActionType actionType) => actionType switch
    {
        Domain.Actions.ActionType.PriceReduction => "price_reduction",
        Domain.Actions.ActionType.Transfer => "transfer",
        Domain.Actions.ActionType.Wholesale => "wholesale",
        Domain.Actions.ActionType.Promotion => "promotion",
        Domain.Actions.ActionType.Other => "other",
        _ => throw new ArgumentOutOfRangeException(nameof(actionType)),
    };

    private static VehicleStatus ParseVehicleStatus(string value) => value switch
    {
        "sold" => Domain.Vehicles.VehicleStatus.Sold,
        "in_stock" => Domain.Vehicles.VehicleStatus.InStock,
        "wholesaled" => Domain.Vehicles.VehicleStatus.Wholesaled,
        _ => throw new FormatException($"Unknown vehicle status '{value}'."),
    };

    private static ActionStatus ParseActionStatus(string value) => value switch
    {
        "proposed" => Domain.Actions.ActionStatus.Proposed,
        "approved" => Domain.Actions.ActionStatus.Approved,
        "done" => Domain.Actions.ActionStatus.Done,
        "cancelled" => Domain.Actions.ActionStatus.Cancelled,
        _ => throw new FormatException($"Unknown action status '{value}'."),
    };

    private static ActionType ParseActionType(string value) => value switch
    {
        "price_reduction" => Domain.Actions.ActionType.PriceReduction,
        "transfer" => Domain.Actions.ActionType.Transfer,
        "wholesale" => Domain.Actions.ActionType.Wholesale,
        "promotion" => Domain.Actions.ActionType.Promotion,
        "other" => Domain.Actions.ActionType.Other,
        _ => throw new FormatException($"Unknown action type '{value}'."),
    };
}
