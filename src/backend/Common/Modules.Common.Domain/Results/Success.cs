namespace Modules.Common.Domain.Results;

/// <summary>
/// Marks a successful operation that has no value to return.
/// </summary>
/// <remarks>Used as <c>Result&lt;Success&gt;</c>, e.g. for "delete user".</remarks>
public readonly record struct Success;
