using Microsoft.AspNetCore.Identity;
using Modules.Common.Domain.Results;

namespace Modules.Users.Domain.Errors;

/// <summary>
/// Every failure the Users module can return.
/// </summary>
/// <remarks>
/// In Domain because Features and Infrastructure both raise them. Failures not about users
/// belong in <see cref="Modules.Common.Domain.Errors.RequestErrors"/>.
/// </remarks>
public static class UserErrors
{
    private const string Prefix = "Users";

    /// <summary>The user id does not exist.</summary>
    public static Error NotFound(string userId) =>
        Error.NotFound($"{Prefix}.{nameof(NotFound)}", $"User '{userId}' was not found.");

    /// <summary>The email or password is wrong.</summary>
    /// <remarks>One error for both, so login can't reveal which emails have accounts.</remarks>
    public static Error InvalidCredentials() =>
        Error.Validation($"{Prefix}.{nameof(InvalidCredentials)}", "Invalid email or password.");

    /// <summary>The account is locked after too many failed sign-in attempts.</summary>
    public static Error LockedOut() =>
        Error.Forbidden($"{Prefix}.{nameof(LockedOut)}", "This account is temporarily locked. Try again later.");

    /// <summary>The access token or refresh token was missing, malformed, expired or already used.</summary>
    public static Error InvalidToken() =>
        Error.Validation($"{Prefix}.{nameof(InvalidToken)}", "The token is invalid or has expired.");

    /// <summary>The named role does not exist.</summary>
    public static Error RoleNotFound(string roleName) =>
        Error.NotFound($"{Prefix}.{nameof(RoleNotFound)}", $"Role '{roleName}' was not found.");

    /// <summary>An admin tried to delete their own account.</summary>
    /// <remarks>The cheapest guard against removing the last admin.</remarks>
    public static Error CannotDeleteSelf() =>
        Error.Conflict($"{Prefix}.{nameof(CannotDeleteSelf)}", "You cannot delete your own account.");

    /// <summary>An admin tried to change their own system role.</summary>
    /// <remarks>Same guard as <see cref="CannotDeleteSelf"/>.</remarks>
    public static Error CannotChangeOwnRole() =>
        Error.Conflict($"{Prefix}.{nameof(CannotChangeOwnRole)}", "You cannot change your own role.");

    /// <summary>Registration failed, e.g. the email is taken or the password is too weak.</summary>
    public static Error RegistrationFailed(IEnumerable<IdentityError> identityErrors) =>
        Error.Conflict($"{Prefix}.{nameof(RegistrationFailed)}", Describe(identityErrors));

    /// <summary>Updating the user failed.</summary>
    public static Error UpdateFailed(IEnumerable<IdentityError> identityErrors) =>
        Error.Failure($"{Prefix}.{nameof(UpdateFailed)}", Describe(identityErrors));

    /// <summary>Deleting the user failed.</summary>
    public static Error DeleteFailed(IEnumerable<IdentityError> identityErrors) =>
        Error.Failure($"{Prefix}.{nameof(DeleteFailed)}", Describe(identityErrors));

    /// <summary>Changing the user's role failed.</summary>
    public static Error RoleUpdateFailed(IEnumerable<IdentityError> identityErrors) =>
        Error.Failure($"{Prefix}.{nameof(RoleUpdateFailed)}", Describe(identityErrors));

    // Flattens Identity's error list into one description.
    private static string Describe(IEnumerable<IdentityError> identityErrors) =>
        string.Join(" ", identityErrors.Select(error => error.Description));
}
