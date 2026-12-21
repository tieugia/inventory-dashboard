using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Database.Configurations;

internal sealed class VehicleActionConfiguration : IEntityTypeConfiguration<VehicleAction>
{
    public void Configure(EntityTypeBuilder<VehicleAction> builder)
    {
        builder.ToTable("vehicle_actions", table =>
        {
            table.HasCheckConstraint("ck_vehicle_actions_type", $"type IN ({SqlCheckHelpers.InList(Enum.GetValues<ActionType>(), EnumValueConverters.ToDatabaseValue)})");
            table.HasCheckConstraint("ck_vehicle_actions_status", $"status IN ({SqlCheckHelpers.InList(Enum.GetValues<ActionStatus>(), EnumValueConverters.ToDatabaseValue)})");
            table.HasCheckConstraint("ck_vehicle_actions_target_price",
                "(target_price IS NULL OR target_price > 0) AND (type <> 'price_reduction' OR target_price IS NOT NULL)");
            table.HasCheckConstraint("ck_vehicle_actions_target_dealership", "target_dealership_id IS NULL OR type = 'transfer'");
            table.HasCheckConstraint("ck_vehicle_actions_version", "version >= 1");
            table.HasCheckConstraint("ck_vehicle_actions_updated_at", "updated_at >= created_at");
        });
        builder.HasKey(action => action.Id);
        builder.Property(action => action.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(action => action.VehicleId).HasColumnName("vehicle_id");
        builder.Property(action => action.Type).HasColumnName("type").HasConversion(EnumValueConverters.ActionType).HasMaxLength(24);
        builder.Property(action => action.Status).HasColumnName("status").HasConversion(EnumValueConverters.ActionStatus).HasMaxLength(16);
        builder.Property(action => action.Note).HasColumnName("note").HasMaxLength(1000);
        builder.Property(action => action.TargetPrice).HasColumnName("target_price").HasPrecision(18, 2);
        builder.Property(action => action.TargetDealershipId).HasColumnName("target_dealership_id");
        builder.Property(action => action.CreatedBy).HasColumnName("created_by").HasMaxLength(100);
        builder.Property(action => action.CreatedAt).HasColumnName("created_at");
        builder.Property(action => action.UpdatedAt).HasColumnName("updated_at");
        builder.Property(action => action.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(action => action.SuggestedType).HasColumnName("suggested_type").HasConversion(EnumValueConverters.ActionType).HasMaxLength(24);
        builder.Property(action => action.SuggestedTargetPrice).HasColumnName("suggested_target_price").HasPrecision(18, 2);
        builder.Property(action => action.PolicyVersion).HasColumnName("policy_version").HasMaxLength(32);
        builder.Ignore(action => action.FollowedSuggestion);
        builder.Ignore(action => action.IsOpen);
        builder.Ignore(action => action.AllowedNextStatuses);

        builder.HasMany(action => action.Events)
            .WithOne()
            .HasForeignKey(auditEvent => auditEvent.ActionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(action => action.Events).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Vehicle>().WithMany().HasForeignKey(action => action.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Dealership>().WithMany().HasForeignKey(action => action.TargetDealershipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(action => new { action.VehicleId, action.CreatedAt });
    }
}
