using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Inventory.Infrastructure.Database;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public const string OpenActionIndexName = "ux_vehicle_actions_one_open_per_vehicle";

    private const int SqliteConstraintErrorCode = 19;
    private const string IsoUtcFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public DbSet<Dealership> Dealerships => Set<Dealership>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleAction> VehicleActions => Set<VehicleAction>();
    public DbSet<ActionEvent> ActionEvents => Set<ActionEvent>();
    public DbSet<Inventory.Domain.Intake.ProcessedEvent> ProcessedEvents => Set<Inventory.Domain.Intake.ProcessedEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DealershipId>().HaveConversion<DealershipIdConverter>();
        configurationBuilder.Properties<VehicleId>().HaveConversion<VehicleIdConverter>();
        configurationBuilder.Properties<ActionId>().HaveConversion<ActionIdConverter>();
        configurationBuilder.Properties<ActionEventId>().HaveConversion<ActionEventIdConverter>();
        configurationBuilder.Properties<Vin>().HaveConversion<VinConverter>();
        configurationBuilder.Properties<Money>().HaveConversion<MoneyToCentsConverter>();
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcIsoTextConverter>().HaveMaxLength(24);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // A dealership's policy is not stored yet: every dealership loaded from the database runs on the default.
        modelBuilder.Ignore<Domain.Prioritization.InventoryPolicy>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);

        modelBuilder.Entity<VehicleAction>()
            .HasIndex(action => action.VehicleId, OpenActionIndexName)
            .IsUnique()
            .HasFilter("\"status\" IN ('proposed', 'approved')");

        modelBuilder.Entity<Vehicle>().Property(vehicle => vehicle.Make).UseCollation("NOCASE");
        modelBuilder.Entity<Vehicle>().Property(vehicle => vehicle.Model).UseCollation("NOCASE");
        modelBuilder.Entity<Dealership>().Property(dealership => dealership.FloorplanRate).HasConversion<RateToPpmConverter>();

        ApplyNamingConvention(modelBuilder);
    }

    public bool IsOpenActionConflict(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintErrorCode } sqliteException
        && sqliteException.Message.Contains("vehicle_actions.vehicle_id", StringComparison.Ordinal);

    private static void ApplyNamingConvention(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName()!;
            static string JoinColumnNames(IEnumerable<IReadOnlyPropertyBase> properties) =>
                string.Join("_", properties.Cast<IReadOnlyProperty>().Select(property => property.GetColumnName()));

            entityType.FindPrimaryKey()!.SetName($"pk_{tableName}");
            foreach (var foreignKey in entityType.GetForeignKeys())
                foreignKey.SetConstraintName($"fk_{tableName}_{JoinColumnNames(foreignKey.Properties)}");
            foreach (var index in entityType.GetIndexes().Where(existing => existing.Name is null))
                index.SetDatabaseName($"{(index.IsUnique ? "ux" : "ix")}_{tableName}_{JoinColumnNames(index.Properties)}");
        }
    }

    private sealed class DealershipIdConverter() : ValueConverter<DealershipId, int>(
        id => id.Value,
        value => new DealershipId(value));

    private sealed class VehicleIdConverter() : ValueConverter<VehicleId, int>(
        id => id.Value,
        value => new VehicleId(value));

    private sealed class ActionIdConverter() : ValueConverter<ActionId, long>(
        id => id.Value,
        value => new ActionId(value));

    private sealed class ActionEventIdConverter() : ValueConverter<ActionEventId, long>(
        id => id.Value,
        value => new ActionEventId(value));

    private sealed class VinConverter() : ValueConverter<Vin, string>(
        vin => vin.Value,
        value => Vin.From(value));

    private sealed class MoneyToCentsConverter() : ValueConverter<Money, long>(
        money => (long)Math.Round(money.Amount * 100m, MidpointRounding.AwayFromZero),
        cents => new Money(cents / 100m));

    private sealed class UtcIsoTextConverter() : ValueConverter<DateTimeOffset, string>(
        timestamp => timestamp.UtcDateTime.ToString(IsoUtcFormat, CultureInfo.InvariantCulture),
        isoText => DateTimeOffset.ParseExact(isoText, IsoUtcFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));

    private sealed class RateToPpmConverter() : ValueConverter<decimal, long>(
        rate => (long)Math.Round(rate * 1_000_000m, MidpointRounding.AwayFromZero),
        partsPerMillion => partsPerMillion / 1_000_000m);
}

internal sealed class InventoryDbContextDesignTimeFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .ReplaceService<IRelationalAnnotationProvider, StronglyTypedIdSqliteAnnotationProvider>()
            .Options);
}
