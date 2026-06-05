using DCS.Domain.Roles;
using DCS.Domain.Workflows;
using Microsoft.EntityFrameworkCore;

namespace DCS.Infrastructure.Persistence;

/// <summary>
/// Persistence contract every consumer depends on (handlers, seeder, endpoints) — NEVER the concrete
/// AppDbContext. This is the "DbContext-by-interface" pattern: it keeps consumers decoupled from EF's
/// concrete context and makes the unit of work swappable and testable.
/// </summary>
public interface IMscDbContext
{
    DbSet<WorkflowDefinition> WorkflowDefinitions { get; }
    DbSet<Stage> Stages { get; }
    DbSet<Gate> Gates { get; }
    DbSet<Role> Roles { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken =
default);
}