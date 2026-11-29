using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Infrastructure.Database.Mapping;

/// <summary>
/// Maps <see cref="Project"/> to its table.
/// </summary>
internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("project");

        builder.HasKey(project => project.Id);

        // Why: Project.Create assigns the id, and EF would otherwise treat a set Guid as "already saved".
        builder.Property(project => project.Id).ValueGeneratedNever();

        builder.Property(project => project.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(project => project.Description).HasMaxLength(Project.DescriptionMaxLength);

        // Cascade: deleting a project deletes its memberships. Same schema, so the FK is allowed.
        builder.HasMany(project => project.Members)
            .WithOne()
            .HasForeignKey(member => member.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why field access: Members is read-only; EF fills the private _members list.
        builder.Navigation(project => project.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
