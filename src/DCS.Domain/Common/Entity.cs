namespace DCS.Domain.Common;

/// <summary>
/// Base for all persisted entities: a Ulid identity + an optimistic-concurrency token.
/// </summary>
public abstract class Entity
{
    public Ulid Id { get; init; } = Ulid.NewUlid();
    public byte[] RowVersion { get; init; } = [];
}