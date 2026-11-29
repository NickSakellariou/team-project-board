namespace Modules.Common.Domain.Results;

/// <content>
/// Implicit conversions into <see cref="Result{TValue}"/>.
/// </content>
/// <remarks>
/// Let a handler write <c>return value;</c> or <c>return UserErrors.NotFound(id);</c>.
/// </remarks>
public readonly partial record struct Result<TValue>
{
    /// <summary>Wraps a value in a successful result.</summary>
    public static implicit operator Result<TValue>(TValue value) => new(value);

    /// <summary>Wraps a single error in a failed result.</summary>
    public static implicit operator Result<TValue>(Error error) => new(error);

    // Why concrete types: C# forbids conversions from interfaces. FromErrors takes any list.
    /// <summary>Wraps several errors in a failed result.</summary>
    public static implicit operator Result<TValue>(List<Error> errors) => new(errors);

    /// <summary>Wraps several errors in a failed result.</summary>
    public static implicit operator Result<TValue>(Error[] errors) => new(errors);

    /// <summary>Creates a successful result. Named alternative to the implicit conversion.</summary>
    public static Result<TValue> FromValue(TValue value) => value;

    /// <summary>Creates a failed result. Named alternative to the implicit conversion.</summary>
    public static Result<TValue> FromError(Error error) => error;

    /// <summary>Creates a failed result from any error collection.</summary>
    public static Result<TValue> FromErrors(IReadOnlyList<Error> errors) => new(errors);
}
