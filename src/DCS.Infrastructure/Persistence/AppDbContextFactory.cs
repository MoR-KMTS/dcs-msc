using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DCS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory so `dotnet ef migrations add` can construct AppDbContext without running the
/// host. The connection string here is a design-time placeholder — migration generation never opens it.
/// </summary>
internal sealed class AppDbContextFactory :
IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=DcsMsc;Trusted_Connection = True; TrustServerCertificate = True; ");

        return new AppDbContext(optionsBuilder.Options);
    }
}