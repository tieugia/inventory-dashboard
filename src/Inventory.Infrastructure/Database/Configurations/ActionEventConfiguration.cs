using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Database.Configurations;

internal sealed class ActionEventConfiguration : IEntityTypeConfiguration<ActionEvent>
{
    public void Configure(EntityTypeBuilder<ActionEvent> builder)
    {
        var allowedStatuses = SqlCheckHelpers.InList(Enum.GetValues<ActionStatus>(), EnumValueConverters.ToDatabaseValue);
        builder.ToTable("action_events", table =>
        {
            table.HasCheckConstraint("ck_action_events_to_status", $"to_status IN ({allowedStatuses})");
            table.HasCheckConstraint("ck_action_events_from_status",
                $"from_status IS NULL OR (from_status IN ({allowedStatuses}) AND from_status <> to_status)");
        });
        builder.HasKey(auditEvent => auditEvent.Id);
        builder.Property(auditEvent => auditEvent.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(auditEvent => auditEvent.ActionId).HasColumnName("action_id");
        builder.Property(auditEvent => auditEvent.FromStatus).HasColumnName("from_status").HasConversion(EnumValueConverters.NullableActionStatus).HasMaxLength(16);
        builder.Property(auditEvent => auditEvent.ToStatus).HasColumnName("to_status").HasConversion(EnumValueConverters.ActionStatus).HasMaxLength(16);
        builder.Property(auditEvent => auditEvent.Actor).HasColumnName("actor").HasMaxLength(100);
        builder.Property(auditEvent => auditEvent.Note).HasColumnName("note").HasMaxLength(1000);
        builder.Property(auditEvent => auditEvent.At).HasColumnName("at");
        builder.HasIndex(auditEvent => new { auditEvent.ActionId, auditEvent.At });
    }
}
