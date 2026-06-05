namespace DCS.Domain.Common;

/// <summary>
/// Outcome of an operation that returns a value of type T on success.
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(bool isSuccess, T? value, Error error) :
base(isSuccess, error)
        => _value = value;

    /// <summary>
    /// The value — valid only when IsSuccess. Reading it on failure is a bug, so it throws.
    /// </summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read Value of a failed result.");

    public static Result<T> Success(T value) => new(true, value,
Error.None);
    public static new Result<T> Failure(Error error) => new(false,
default, error);

    /// <summary>
    /// Lets a factory `return someError;` and have it become a failed Result&lt;T&gt;.
    /// </summary>
    public static implicit operator Result<T>(Error error) =>
Failure(error);
}