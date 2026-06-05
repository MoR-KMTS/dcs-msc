using DCS.Domain.Roles;
using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCS.Tests;

public sealed class ConcurrencyTests : IDisposable
{
    private readonly DbContextOptions<AppDbContext> _options;

    public ConcurrencyTests()
    {
        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=DcsMsc_ConcurrencyTest;" +

"Trusted_Connection=True;TrustServerCertificate=True;").Options;

        using var context = new AppDbContext(_options);
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();

        context.Roles.Add(Role.Create("POW-4", "Power Authority Representative", "authority").Value);
        context.SaveChanges();
    }

    [Fact]
    public async Task
Saving_a_stale_RowVersion_throws_DbUpdateConcurrencyException()
    {
        await using var context1 = new AppDbContext(_options);
        await using var context2 = new AppDbContext(_options);

        var role1 = await context1.Roles.SingleAsync();
        var role2 = await context2.Roles.SingleAsync();   // same row, separate context

        // Context 1 updates first — advances the row's RowVersion in the database.
        context1.Entry(role1).Property("Name").CurrentValue = "Renamed by user 1";
        await context1.SaveChangesAsync();

        // Context 2 still holds the OLD RowVersion — its save must be rejected.
        context2.Entry(role2).Property("Name").CurrentValue = "Renamed by user 2";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => context2.SaveChangesAsync());
    }

    public void Dispose()
    {
        using var context = new AppDbContext(_options);
        context.Database.EnsureDeleted();
    }
}