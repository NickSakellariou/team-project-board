using FluentValidation;

namespace Modules.Users.Features.Features.RegisterUser;

/// <summary>
/// Validates <see cref="RegisterUserRequest"/>.
/// </summary>
/// <remarks>
/// Shape only; "email taken" is the handler's. The password rules repeat Identity's for a
/// clearer 400.
/// </remarks>
public sealed class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    /// <summary>Initialises the rules.</summary>
    public RegisterUserRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.")
            .MaximumLength(256).WithMessage("Email must be 256 characters or fewer.");

        RuleFor(request => request.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            // Why a cap: hashing a huge password burns CPU.
            .MaximumLength(128).WithMessage("Password must be 128 characters or fewer.");

        RuleFor(request => request.DisplayName)
            .NotEmpty().WithMessage("Display name is required.")
            .MaximumLength(128).WithMessage("Display name must be 128 characters or fewer.");
    }
}
