using FluentValidation;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Policies;

namespace Modules.Users.Features.Features.UpdateUserRole;

/// <summary>
/// Validates <see cref="UpdateUserRoleRequest"/>.
/// </summary>
public sealed class UpdateUserRoleRequestValidator : AbstractValidator<UpdateUserRoleRequest>
{
    /// <summary>Initialises the rules.</summary>
    public UpdateUserRoleRequestValidator()
    {
        RuleFor(request => request.Role)
            .NotEmpty().WithMessage("Role is required.")
            // For a clear 400 on typos; the handler still checks the database.
            .Must(SystemRoles.All.Contains)
            .WithMessage($"Role must be one of: {string.Join(", ", SystemRoles.All)}.");
    }
}
