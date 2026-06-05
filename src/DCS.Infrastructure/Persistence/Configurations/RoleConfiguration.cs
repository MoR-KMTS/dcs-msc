using DCS.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DCS.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles", "msc");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.Property(x => x.Code).IsRequired().HasMaxLength(32);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Family).IsRequired().HasMaxLength(64);

        builder.HasIndex(x => x.Code).IsUnique();

        // NOTE: Role declares NO navigation back into Gate/Stage. Combined with Gate having no Role
        // navigation, EF cannot infer any cross-context FK — D-4 is enforced by shape, not just config.
    }
}