using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261219110542_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "dealerships",
            columns: table => new
            {
                id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                time_zone = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                aging_threshold_days = table.Column<int>(type: "INTEGER", nullable: false),
                floorplan_rate = table.Column<long>(type: "INTEGER", precision: 9, scale: 6, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_dealerships", x => x.id);
                table.CheckConstraint("ck_dealerships_aging_threshold_days", "aging_threshold_days BETWEEN 1 AND 3650");
                table.CheckConstraint("ck_dealerships_floorplan_rate", "floorplan_rate >= 0");
            });

        migrationBuilder.CreateTable(
            name: "vehicles",
            columns: table => new
            {
                id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                vin = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 17, nullable: false),
                dealership_id = table.Column<int>(type: "INTEGER", nullable: false),
                make = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                model = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false, collation: "NOCASE"),
                year = table.Column<int>(type: "INTEGER", nullable: false),
                trim = table.Column<string>(type: "TEXT", maxLength: 60, nullable: true),
                stocked_on = table.Column<DateOnly>(type: "TEXT", nullable: false),
                cost_price = table.Column<long>(type: "INTEGER", precision: 18, scale: 2, nullable: false),
                list_price = table.Column<long>(type: "INTEGER", precision: 18, scale: 2, nullable: false),
                status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                sold_on = table.Column<DateOnly>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_vehicles", x => x.id);
                table.CheckConstraint("ck_vehicles_prices", "cost_price >= 0 AND list_price >= 0");
                table.CheckConstraint("ck_vehicles_sold_on", "(status = 'sold' AND sold_on IS NOT NULL AND sold_on >= stocked_on) OR (status = 'in_stock' AND sold_on IS NULL)");
                table.CheckConstraint("ck_vehicles_status", "status IN ('in_stock', 'sold')");
                table.CheckConstraint("ck_vehicles_year", "year BETWEEN 1900 AND 2100");
                table.ForeignKey(
                    name: "fk_vehicles_dealership_id",
                    column: x => x.dealership_id,
                    principalTable: "dealerships",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "vehicle_actions",
            columns: table => new
            {
                id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                vehicle_id = table.Column<int>(type: "INTEGER", nullable: false),
                type = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                note = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                target_price = table.Column<long>(type: "INTEGER", precision: 18, scale: 2, nullable: true),
                target_dealership_id = table.Column<int>(type: "INTEGER", nullable: true),
                created_by = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                created_at = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                updated_at = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_vehicle_actions", x => x.id);
                table.CheckConstraint("ck_vehicle_actions_status", "status IN ('proposed', 'approved', 'done', 'cancelled')");
                table.CheckConstraint("ck_vehicle_actions_target_dealership", "target_dealership_id IS NULL OR type = 'transfer'");
                table.CheckConstraint("ck_vehicle_actions_target_price", "(target_price IS NULL OR target_price > 0) AND (type <> 'price_reduction' OR target_price IS NOT NULL)");
                table.CheckConstraint("ck_vehicle_actions_type", "type IN ('price_reduction', 'transfer', 'wholesale', 'promotion', 'other')");
                table.CheckConstraint("ck_vehicle_actions_updated_at", "updated_at >= created_at");
                table.CheckConstraint("ck_vehicle_actions_version", "version >= 1");
                table.ForeignKey(
                    name: "fk_vehicle_actions_target_dealership_id",
                    column: x => x.target_dealership_id,
                    principalTable: "dealerships",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicle_actions_vehicle_id",
                    column: x => x.vehicle_id,
                    principalTable: "vehicles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "action_events",
            columns: table => new
            {
                id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                action_id = table.Column<long>(type: "INTEGER", nullable: false),
                from_status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: true),
                to_status = table.Column<string>(type: "TEXT", maxLength: 16, nullable: false),
                actor = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                note = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                at = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_action_events", x => x.id);
                table.CheckConstraint("ck_action_events_from_status", "from_status IS NULL OR (from_status IN ('proposed', 'approved', 'done', 'cancelled') AND from_status <> to_status)");
                table.CheckConstraint("ck_action_events_to_status", "to_status IN ('proposed', 'approved', 'done', 'cancelled')");
                table.ForeignKey(
                    name: "fk_action_events_action_id",
                    column: x => x.action_id,
                    principalTable: "vehicle_actions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_action_events_action_id_at",
            table: "action_events",
            columns: new[] { "action_id", "at" });

        migrationBuilder.CreateIndex(
            name: "ux_dealerships_name",
            table: "dealerships",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_vehicle_actions_target_dealership_id",
            table: "vehicle_actions",
            column: "target_dealership_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicle_actions_vehicle_id_created_at",
            table: "vehicle_actions",
            columns: new[] { "vehicle_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ux_vehicle_actions_one_open_per_vehicle",
            table: "vehicle_actions",
            column: "vehicle_id",
            unique: true,
            filter: "\"status\" IN ('proposed', 'approved')");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_dealership_id_make_model",
            table: "vehicles",
            columns: new[] { "dealership_id", "make", "model" });

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_dealership_id_status_stocked_on",
            table: "vehicles",
            columns: new[] { "dealership_id", "status", "stocked_on" });

        migrationBuilder.CreateIndex(
            name: "ux_vehicles_vin",
            table: "vehicles",
            column: "vin",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "action_events");

        migrationBuilder.DropTable(
            name: "vehicle_actions");

        migrationBuilder.DropTable(
            name: "vehicles");

        migrationBuilder.DropTable(
            name: "dealerships");
    }
}
