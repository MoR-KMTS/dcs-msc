using DCS.Domain.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

internal sealed class GateConfiguration : IEntityTypeConfiguration<Gate>
{
    public void Configure(EntityTypeBuilder<Gate> builder)
    {
        builder.ToTable("Gates", "msc");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x =>
x.Primitive).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.ApproverCount).IsRequired();

        // ---- D-4 cross-context boundary ----
        // ApproverRoleId references a Role in a SEPARATE bounded context. It is mapped as a plain
        // Ulid value (nvarchar(26) via the global convention) with NO HasOne<Role>() and NO foreign
        // key to msc.Roles. The non-unique index supports lookups without creating a relational link.
        builder.Property(x => x.ApproverRoleId).IsRequired();
        builder.HasIndex(x => x.ApproverRoleId);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}