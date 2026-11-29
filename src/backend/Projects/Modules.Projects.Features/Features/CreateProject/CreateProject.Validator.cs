using FluentValidation;
using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Features.Features.CreateProject;

/// <summary>
/// Validates <see cref="CreateProjectRequest"/>.
/// </summary>
public sealed class CreateProjectRequestValidator : AbstractValidator<CreateProjectRequest>
{
    /// <summary>Initialises the rules.</summary>
    public CreateProjectRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty().WithMessage("Name is required.")
            .MaximumLength(Project.NameMaxLength)
            .WithMessage($"Name must be {Project.NameMaxLength} characters or fewer.");

        // Null passes: the description is optional.
        RuleFor(request => request.Description)
            .MaximumLength(Project.DescriptionMaxLength)
            .WithMessage($"Description must be {Project.DescriptionMaxLength} characters or fewer.");
    }
}
