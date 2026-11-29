namespace Modules.Projects.Tests.Integration.Configuration;

/// <summary>
/// Shares one <see cref="ProjectsApiFactory"/> across every test class in this project.
/// </summary>
/// <remarks>One container per run, not per class. Tests run sequentially, which keeps Respawn safe.</remarks>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ProjectsApiFactory>
{
    public const string Name = "Projects API";
}
