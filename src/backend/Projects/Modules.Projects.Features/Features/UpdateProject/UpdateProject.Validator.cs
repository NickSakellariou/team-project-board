using FluentValidation;
using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Features.Features.UpdateProject;

/// <summary>
/// Validates <see cref="UpdateProjectRequest"/>.
/// </summary>
public sealed class UpdateProjectRequestValidator : AbstractValidator<UpdateProjectRequest>
{
    /// <summary>Initialises the rules.</summary>
    public UpdateProjectRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(Project.NameMaxLength)
            .WithMessage($"Name must be {Project.NameMaxLength} characters or fewer.");

        RuleFor(request => request.Description)
            .MaximumLength(Project.DescriptionMaxLength)
            .WithMessage($"Description must be {Project.DescriptionMaxLength} characters or fewer.");
    }
}
