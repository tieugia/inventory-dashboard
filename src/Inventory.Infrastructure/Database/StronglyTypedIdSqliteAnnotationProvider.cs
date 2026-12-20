using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Sqlite.Metadata.Internal;

namespace Inventory.Infrastructure.Database;

#pragma warning disable EF1001 // Internal EF Core API usage: fixes SQLite Autoincrement annotation for integer-backed strongly-typed IDs.
internal sealed class StronglyTypedIdSqliteAnnotationProvider(RelationalAnnotationProviderDependencies dependencies)
    : SqliteAnnotationProvider(dependencies)
{
    public override IEnumerable<IAnnotation> For(IColumn column, bool designTime)
    {
        var annotations = base.For(column, designTime).ToList();
        var hasAutoincrement = annotations.Any(annotation => annotation.Name == SqliteAnnotationNames.Autoincrement);

        if (!hasAutoincrement && column.PropertyMappings.Any(mapping =>
                mapping.Property.ValueGenerated == ValueGenerated.OnAdd
                && mapping.Property.GetValueConverter()?.ProviderClrType is { } providerType
                && (providerType == typeof(int) || providerType == typeof(long))))
        {
            annotations.Add(new Annotation(SqliteAnnotationNames.Autoincrement, true));
        }

        return annotations;
    }
}
#pragma warning restore EF1001
