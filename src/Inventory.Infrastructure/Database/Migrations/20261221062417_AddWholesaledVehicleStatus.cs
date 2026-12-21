using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261221062417_AddWholesaledVehicleStatus : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_vehicles_sold_on",
            table: "vehicles");

        migrationBuilder.DropCheckConstraint(
            name: "ck_vehicles_status",
            table: "vehicles");

        migrationBuilder.AddCheckConstraint(
            name: "ck_vehicles_sold_on",
            table: "vehicles",
            sql: "(status IN ('sold', 'wholesaled') AND sold_on IS NOT NULL AND sold_on >= stocked_on) OR (status = 'in_stock' AND sold_on IS NULL)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_vehicles_status",
            table: "vehicles",
            sql: "status IN ('in_stock', 'sold', 'wholesaled')");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_vehicles_sold_on",
            table: "vehicles");

        migrationBuilder.DropCheckConstraint(
            name: "ck_vehicles_status",
            table: "vehicles");

        migrationBuilder.AddCheckConstraint(
            name: "ck_vehicles_sold_on",
            table: "vehicles",
            sql: "(status = 'sold' AND sold_on IS NOT NULL AND sold_on >= stocked_on) OR (status = 'in_stock' AND sold_on IS NULL)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_vehicles_status",
            table: "vehicles",
            sql: "status IN ('in_stock', 'sold')");
    }
}
