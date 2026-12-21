using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261221093129_AddProcessedEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "processed_events",
            columns: table => new
            {
                idempotency_key = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                type = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false),
                fingerprint = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 64, nullable: false),
                vehicle_id = table.Column<int>(type: "INTEGER", nullable: false),
                closed_action_id = table.Column<long>(type: "INTEGER", nullable: true),
                processed_at = table.Column<string>(type: "TEXT", maxLength: 24, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_processed_events", x => x.idempotency_key);
                table.CheckConstraint("ck_processed_events_type", "type IN ('vehicle_received', 'vehicle_sold')");
            });

        migrationBuilder.CreateIndex(
            name: "ix_processed_events_vehicle_id",
            table: "processed_events",
            column: "vehicle_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "processed_events");
    }
}
