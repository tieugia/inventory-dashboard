using Inventory.Domain.Intake;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Database.Configurations;

internal sealed class ProcessedEventConfiguration : IEntityTypeConfiguration<ProcessedEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedEvent> builder)
    {
        builder.ToTable("processed_events", table =>
            table.HasCheckConstraint("ck_processed_events_type", "type IN ('vehicle_received', 'vehicle_sold')"));
        builder.HasKey(processed => processed.IdempotencyKey);
        builder.Property(processed => processed.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(ProcessedEvent.MaxKeyLength);
        builder.Property(processed => processed.Type).HasColumnName("type").HasMaxLength(24)
            .HasConversion(
                type => type == InventoryEventType.VehicleReceived ? "vehicle_received" : "vehicle_sold",
                text => text == "vehicle_received" ? InventoryEventType.VehicleReceived : InventoryEventType.VehicleSold);
        builder.Property(processed => processed.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64).IsFixedLength();
        builder.Property(processed => processed.VehicleId).HasColumnName("vehicle_id");
        builder.Property(processed => processed.ClosedActionId).HasColumnName("closed_action_id");
        builder.Property(processed => processed.ProcessedAt).HasColumnName("processed_at");
        builder.HasIndex(processed => processed.VehicleId);
    }
}
