using FluentValidation;
using Modules.Projects.Features.Features.Shared.Requests;

namespace Modules.Projects.Features.Features.UpdateProjectMemberRole;

/// <summary>
/// Validates <see cref="UpdateProjectMemberRoleRequest"/>.
/// </summary>
public sealed class UpdateProjectMemberRoleRequestValidator : AbstractValidator<UpdateProjectMemberRoleRequest>
{
    /// <summary>Initialises the rules.</summary>
    public UpdateProjectMemberRoleRequestValidator()
    {
        RuleFor(request => request.Role)
            .Must(ProjectRoleNames.IsKnown).WithMessage(ProjectRoleNames.UnknownRoleMessage);
    }
}
