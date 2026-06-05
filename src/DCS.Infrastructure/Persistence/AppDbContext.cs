using DCS.Domain.Roles;
using DCS.Domain.Workflows;
using DCS.Infrastructure.Persistence.Configurations;
using DCS.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence;

/// <summary>
/// The single concrete EF Core context. Implements <see cref="IMscDbContext"/> so consumers depend on
/// the interface, never this type. Registers the global Ulid convention and applies all entity
/// configurations by assembly scan.
/// </summary>
public sealed class AppDbContext : DbContext, IMscDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<WorkflowDefinition> WorkflowDefinitions =>
Set<WorkflowDefinition>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<Gate> Gates => Set<Gate>();
    public DbSet<Role> Roles => Set<Role>();

    protected override void
ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Every Ulid (all four PKs + Gate.ApproverRoleId + the intra-context FKs) → nvarchar(26).
        configurationBuilder.Properties<Ulid>()
            .HaveMaxLength(26)
            .HaveConversion<UlidToStringConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Discovers WorkflowDefinitionConfiguration, StageConfiguration, GateConfiguration,
        // RoleConfiguration — no hand-registration.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GateConfiguration).Assembly);
    }
}