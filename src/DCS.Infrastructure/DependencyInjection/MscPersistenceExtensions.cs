using DCS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DCS.Infrastructure;

public static class MscPersistenceExtensions
{
    public static IServiceCollection AddMscPersistence(this
IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
      options.UseSqlServer(connectionString,
          sql =>
  sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery)));
        services.AddScoped<IMscDbContext>(sp =>
sp.GetRequiredService<AppDbContext>());
        return services;
    }

    /// <summary>Applies any pending EF Core migrations (call inDevelopment startup).</summary>
    public static async Task ApplyMscMigrationsAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext =
scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}