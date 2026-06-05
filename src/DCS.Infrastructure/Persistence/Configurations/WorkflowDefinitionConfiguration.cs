using DCS.Domain.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

internal sealed class WorkflowDefinitionConfiguration :
IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> builder)
    {
        builder.ToTable("WorkflowDefinitions", "msc");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Version).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();

        // A workflow is unique by (Code, Version) — multiple versions of "MSC" can coexist.
        builder.HasIndex(x => new { x.Code, x.Version }).IsUnique();

        // Intra-context relationship (both in msc): Definition has many Stages, child carries the FK.
        builder.HasMany(x => x.Stages)
            .WithOne()
            .HasForeignKey(s => s.WorkflowDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Load rows into the private _stages backing field (Stages is read - only).
        builder.Navigation(x =>
x.Stages).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}