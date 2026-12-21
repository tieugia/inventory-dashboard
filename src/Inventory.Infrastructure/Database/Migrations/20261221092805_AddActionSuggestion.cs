using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261221092805_AddActionSuggestion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "policy_version",
            table: "vehicle_actions",
            type: "TEXT",
            maxLength: 32,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "suggested_target_price",
            table: "vehicle_actions",
            type: "INTEGER",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "suggested_type",
            table: "vehicle_actions",
            type: "TEXT",
            maxLength: 24,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "policy_version",
            table: "vehicle_actions");

        migrationBuilder.DropColumn(
            name: "suggested_target_price",
            table: "vehicle_actions");

        migrationBuilder.DropColumn(
            name: "suggested_type",
            table: "vehicle_actions");
    }
}
