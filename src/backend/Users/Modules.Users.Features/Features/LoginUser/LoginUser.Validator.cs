using FluentValidation;

namespace Modules.Users.Features.Features.LoginUser;

/// <summary>
/// Validates <see cref="LoginUserRequest"/>.
/// </summary>
/// <remarks>Presence only: the password policy would lock out passwords set under an older one.</remarks>
public sealed class LoginUserRequestValidator : AbstractValidator<LoginUserRequest>
{
    /// <summary>Initialises the rules.</summary>
    public LoginUserRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty().WithMessage("Email is required.");

        RuleFor(request => request.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}
