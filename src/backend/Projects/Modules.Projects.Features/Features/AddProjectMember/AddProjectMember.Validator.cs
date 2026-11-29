using FluentValidation;
using Modules.Projects.Features.Features.Shared.Requests;

namespace Modules.Projects.Features.Features.AddProjectMember;

/// <summary>
/// Validates <see cref="AddProjectMemberRequest"/>.
/// </summary>
/// <remarks>Shape only; whether the user exists is the handler's question.</remarks>
public sealed class AddProjectMemberRequestValidator : AbstractValidator<AddProjectMemberRequest>
{
    /// <summary>Initialises the rules.</summary>
    public AddProjectMemberRequestValidator()
    {
        RuleFor(request => request.UserId)
            .NotEmpty().WithMessage("User id is required.")
            // Why 450: the column's length, which is Identity's key length.
            .MaximumLength(450).WithMessage("User id must be 450 characters or fewer.");

        RuleFor(request => request.Role)
            .Must(ProjectRoleNames.IsKnown).WithMessage(ProjectRoleNames.UnknownRoleMessage);
    }
}
