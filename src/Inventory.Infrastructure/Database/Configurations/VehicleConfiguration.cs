using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Database.Configurations;

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("vehicles", table =>
        {
            table.HasCheckConstraint("ck_vehicles_status", $"status IN ({SqlCheckHelpers.InList(Enum.GetValues<VehicleStatus>(), EnumValueConverters.ToDatabaseValue)})");
            table.HasCheckConstraint("ck_vehicles_sold_on",
                "(status IN ('sold', 'wholesaled') AND sold_on IS NOT NULL AND sold_on >= stocked_on) OR (status = 'in_stock' AND sold_on IS NULL)");
            table.HasCheckConstraint("ck_vehicles_prices", "cost_price >= 0 AND list_price >= 0");
            table.HasCheckConstraint("ck_vehicles_year", "year BETWEEN 1900 AND 2100");
        });
        builder.HasKey(vehicle => vehicle.Id);
        builder.Property(vehicle => vehicle.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(vehicle => vehicle.Vin).HasColumnName("vin").HasMaxLength(Vin.Length).IsFixedLength();
        builder.Property(vehicle => vehicle.DealershipId).HasColumnName("dealership_id");
        builder.Property(vehicle => vehicle.Make).HasColumnName("make").HasMaxLength(60);
        builder.Property(vehicle => vehicle.Model).HasColumnName("model").HasMaxLength(60);
        builder.Property(vehicle => vehicle.Year).HasColumnName("year");
        builder.Property(vehicle => vehicle.Trim).HasColumnName("trim").HasMaxLength(60);
        builder.Property(vehicle => vehicle.StockedOn).HasColumnName("stocked_on");
        builder.Property(vehicle => vehicle.CostPrice).HasColumnName("cost_price").HasPrecision(18, 2);
        builder.Property(vehicle => vehicle.ListPrice).HasColumnName("list_price").HasPrecision(18, 2);
        builder.Property(vehicle => vehicle.Status).HasColumnName("status").HasConversion(EnumValueConverters.VehicleStatus).HasMaxLength(16);
        builder.Property(vehicle => vehicle.SoldOn).HasColumnName("sold_on");

        builder.HasOne<Dealership>().WithMany().HasForeignKey(vehicle => vehicle.DealershipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(vehicle => vehicle.Vin).IsUnique();
        builder.HasIndex(vehicle => new { vehicle.DealershipId, vehicle.Status, vehicle.StockedOn });
        builder.HasIndex(vehicle => new { vehicle.DealershipId, vehicle.Make, vehicle.Model });
    }
}
