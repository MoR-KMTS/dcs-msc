using DCS.Domain.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

internal sealed class StageConfiguration :
IEntityTypeConfiguration<Stage>
{
    public void Configure(EntityTypeBuilder<Stage> builder)
    {
        builder.ToTable("Stages", "msc");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.Property(x => x.Number).IsRequired();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x =>
x.Description).IsRequired().HasMaxLength(1000);

        // Stage numbers are unique within a given definition.
        builder.HasIndex(x => new
        {
            x.WorkflowDefinitionId,
            x.Number
        }).IsUnique();

        builder.HasMany(x => x.Gates)
            .WithOne()
            .HasForeignKey(g => g.StageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x =>
x.Gates).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}