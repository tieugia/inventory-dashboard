using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Database.Configurations;

internal sealed class DealershipConfiguration : IEntityTypeConfiguration<Dealership>
{
    public void Configure(EntityTypeBuilder<Dealership> builder)
    {
        builder.ToTable("dealerships", table =>
        {
            table.HasCheckConstraint("ck_dealerships_aging_threshold_days", "aging_threshold_days BETWEEN 1 AND 3650");
            table.HasCheckConstraint("ck_dealerships_floorplan_rate", "floorplan_rate >= 0");
        });
        builder.HasKey(dealership => dealership.Id);
        builder.Property(dealership => dealership.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(dealership => dealership.Name).HasColumnName("name").HasMaxLength(200);
        builder.Property(dealership => dealership.TimeZone).HasColumnName("time_zone").HasMaxLength(64);
        builder.Property(dealership => dealership.AgingThresholdDays).HasColumnName("aging_threshold_days");
        builder.Property(dealership => dealership.FloorplanRate).HasColumnName("floorplan_rate").HasPrecision(9, 6);
        builder.Ignore(dealership => dealership.Policy);
        builder.HasIndex(dealership => dealership.Name).IsUnique();
    }
}
