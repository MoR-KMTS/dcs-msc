using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DCS.Infrastructure.Persistence.Conversions;

/// <summary>
/// Round-trips a <see cref="Ulid"/> to its 26-character canonical string form so EF Core can
/// persist Ulid keys (and the cross-context ApproverRoleId) as nvarchar(26). Registered globally
/// via ConfigureConventions in AppDbContext (Step 8), so every Ulid property is mapped consistently.
/// </summary>
public sealed class UlidToStringConverter : ValueConverter<Ulid, string>
{
    public UlidToStringConverter()
        : base(
            ulid => ulid.ToString(),
            value => Ulid.Parse(value, null))
    {
    }
}