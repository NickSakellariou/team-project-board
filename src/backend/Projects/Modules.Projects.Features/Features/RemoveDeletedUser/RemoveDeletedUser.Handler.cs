using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Events;
using Modules.Projects.Domain.Entities;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Infrastructure.Database;
using Modules.Users.PublicApi.Events;

namespace Modules.Projects.Features.Features.RemoveDeletedUser;

/// <summary>
/// Removes a deleted user from every project they belonged to. No endpoint: reacts to
/// <see cref="UserDeletedEvent"/>.
/// </summary>
/// <remarks>
/// Business rule: an orphaned project gets its longest-standing member as owner, and a project
/// left empty is deleted. Compensates for the FK that can't cross schemas (ADR-0007).
/// </remarks>
internal sealed class RemoveDeletedUserHandler(
    ProjectsDbContext dbContext,
    ILogger<RemoveDeletedUserHandler> logger) : IEventHandler<UserDeletedEvent>
{
    /// <inheritdoc />
    public async Task HandleAsync(UserDeletedEvent @event, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var userId = @event.UserId;

        var projects = await dbContext.Projects
            .Include(project => project.Members)
            .Where(project => project.Members.Any(member => member.UserId == userId))
            .ToListAsync(cancellationToken);

        var outcomes = new List<(Project Project, ProjectMember? Promoted, bool Deleted)>();

        foreach (var project in projects)
        {
            var promoted = project.RemoveDeletedMember(userId);
            var isEmpty = project.Members.Count == 0;

            if (isEmpty)
            {
                dbContext.Projects.Remove(project);
            }

            outcomes.Add((project, promoted, isEmpty));
        }

        // One save, so either every project is cleaned up or none is.
        await dbContext.SaveChangesAsync(cancellationToken);

        // Logged after saving, so the log never claims a change that rolled back.
        foreach (var (project, promoted, deleted) in outcomes)
        {
            if (deleted)
            {
                logger.EmptyProjectDeleted(project.Id, userId);
                continue;
            }

            logger.DeletedUserRemoved(userId, project.Id);

            if (promoted is not null)
            {
                logger.OwnerPromotedAfterUserDeletion(promoted.UserId, project.Id);
            }
        }
    }
}
