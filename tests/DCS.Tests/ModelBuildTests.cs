using DCS.Domain.Roles;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DCS.Tests;

public sealed class ModelBuildTests
{
    // Builds the relational model WITHOUT opening a connection — the string is never dialed.
    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()

.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=ModelBuildOnly;")
            .Options;
        using var context = new AppDbContext(options);
        return context.Model;
    }

    [Fact]
    public void Every_entity_is_in_the_msc_schema()
    {
        var model = BuildModel();

        foreach (var entityType in model.GetEntityTypes())
        {
            Assert.Equal("msc", entityType.GetSchema());
        }
    }

    [Fact]
    public void Every_entity_has_a_RowVersion_concurrency_token()
    {
        var model = BuildModel();

        foreach (var entityType in model.GetEntityTypes())
        {
            var rowVersion = entityType.FindProperty("RowVersion");
            Assert.NotNull(rowVersion);
            Assert.True(rowVersion.IsConcurrencyToken);
        }
    }

    [Fact]
    public void Every_key_is_a_Ulid_stored_as_nvarchar_26()
    {
        var model = BuildModel();

        foreach (var entityType in model.GetEntityTypes())
        {
            var key = entityType.FindPrimaryKey();
            Assert.NotNull(key);

            var id = Assert.Single(key.Properties);
            Assert.Equal("Id", id.Name);
            Assert.Equal(typeof(Ulid), id.ClrType);
            Assert.Equal(26, id.GetMaxLength());

            var converter = id.GetValueConverter();
            Assert.NotNull(converter);
            Assert.Equal(typeof(string), converter.ProviderClrType);
        }
    }

    [Fact]
    public void
No_entity_navigates_to_Role_and_Role_has_no_incoming_foreign_keys()
    {
        var model = BuildModel();

        // (a) No navigation property anywhere points at Role.
        foreach (var entityType in model.GetEntityTypes())
        {
            foreach (var navigation in entityType.GetNavigations())
            {
                Assert.NotEqual(typeof(Role),
navigation.TargetEntityType.ClrType);
            }
        }

        // (b) No foreign key in the whole model references Role.
        var role = model.FindEntityType(typeof(Role));
        Assert.NotNull(role);
        Assert.Empty(role.GetReferencingForeignKeys());
    }
}