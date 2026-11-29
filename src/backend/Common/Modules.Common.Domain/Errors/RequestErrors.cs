using Modules.Common.Domain.Results;

namespace Modules.Common.Domain.Errors;

/// <summary>
/// Failures about the incoming request itself, rather than about any one module's subject.
/// </summary>
/// <remarks>
/// Only errors that read the same in every module; module concepts go in that module's errors.
/// </remarks>
public static class RequestErrors
{
    private const string Prefix = "Request";

    /// <summary>The request is not authenticated, or its token carries no user id.</summary>
    public static Error NotAuthenticated() =>
        Error.Unauthorized($"{Prefix}.{nameof(NotAuthenticated)}", "The request is not authenticated.");
}
