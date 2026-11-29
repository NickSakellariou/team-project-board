using System.Diagnostics.CodeAnalysis;

namespace Modules.Common.Domain.Results;

/// <summary>
/// Entry point for creating successful results that carry no value.
/// </summary>
public static class Result
{
    /// <summary>Gets the singleton success marker. See <see cref="Results.Success"/>.</summary>
    public static Success Success => default;
}

/// <summary>
/// The result of an operation: either a <typeparamref name="TValue"/> or a list of
/// <see cref="Error"/>s, never both and never neither.
/// </summary>
/// <typeparam name="TValue">The type returned when the operation succeeds.</typeparam>
/// <remarks>
/// Every handler returns one; exceptions are for bugs and outages. Built through implicit
/// conversions (<c>return value;</c> or <c>return error;</c>). See
/// <c>docs/concepts/result-pattern.md</c>.
/// </remarks>
[SuppressMessage("Style", "IDE0032:Use auto property",
    Justification = "The backing field is read directly by Value, which guards access with IsError.")]
public readonly partial record struct Result<TValue> : IResult<TValue>
{
    private readonly TValue? _value;

    private Result(TValue value)
    {
        ArgumentNullException.ThrowIfNull(value);

        _value = value;
        Errors = [];
    }

    private Result(Error error)
    {
        _value = default;
        Errors = [error];
    }

    private Result(IReadOnlyList<Error> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Count == 0)
        {
            throw new ArgumentException(
                "Cannot create a failed Result<TValue> with no errors. Provide at least one.",
                nameof(errors));
        }

        _value = default;
        Errors = errors;
    }

    /// <inheritdoc />
    public bool IsSuccess => Errors.Count == 0;

    /// <inheritdoc />
    public bool IsError => Errors.Count > 0;

    /// <inheritdoc />
    public IReadOnlyList<Error> Errors { get; } = [];

    /// <summary>Gets the value produced on success.</summary>
    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public TValue? Value =>
        IsError
            // Why throw: a forgotten IsError check fails here, not as a null somewhere else.
            ? throw new InvalidOperationException(
                "Value cannot be read when the result has errors. Check IsSuccess or IsError first.")
            : _value;

    /// <summary>Gets the first error.</summary>
    /// <exception cref="InvalidOperationException">The result is a success.</exception>
    public Error FirstError =>
        IsError
            ? Errors[0]
            : throw new InvalidOperationException(
                "FirstError cannot be read when the result has no errors. Check IsError first.");
}
