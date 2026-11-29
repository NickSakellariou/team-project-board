using Microsoft.EntityFrameworkCore;
using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Infrastructure.Database;

/// <summary>
/// The Projects module's database session.
/// </summary>
/// <remarks>Maps the <c>projects</c> schema only; users are referenced by id (ADR-0007).</remarks>
public sealed class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options) : DbContext(options)
{
    /// <summary>Gets the projects.</summary>
    public DbSet<Project> Projects => Set<Project>();

    /// <summary>Gets every membership of every project.</summary>
    /// <remarks>For queries across projects; change members through <see cref="Project"/>.</remarks>
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.HasDefaultSchema(DbConsts.Schema);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProjectsDbContext).Assembly);
    }
}
