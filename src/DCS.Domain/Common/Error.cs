namespace DCS.Domain.Common;


/// <summary>
/// An expected failure: a stable Code plus a human-readable Message.
/// </summary>
public sealed record Error(string Code, string Message)
{
    /// <summary>
    /// The "no error" sentinel used by successful results.
    /// </summary>
    public static readonly Error None = new(string.Empty, string.Empty);

    public static Error Validation(string message) => new("Validation",
message);
    public static Error NotFound(string message) => new("NotFound",
message);
}