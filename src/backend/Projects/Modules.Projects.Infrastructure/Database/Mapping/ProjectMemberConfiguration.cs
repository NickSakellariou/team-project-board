using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Infrastructure.Database.Mapping;

/// <summary>
/// Maps <see cref="ProjectMember"/> to its table.
/// </summary>
internal sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("project_member");

        // The pair is the key, so the database itself refuses a duplicate membership.
        builder.HasKey(member => new { member.ProjectId, member.UserId });

        // No FK to users.user: it's in another schema (ADR-0007). 450 matches Identity's key length.
        builder.Property(member => member.UserId).HasMaxLength(450);

        // Why as a string: an integer would silently change meaning if the enum were reordered.
        builder.Property(member => member.Role).HasConversion<string>().HasMaxLength(16);

        // Supports "list my projects", which filters on the user, not the project.
        builder.HasIndex(member => member.UserId).HasDatabaseName("ix_project_member_user_id");
    }
}
