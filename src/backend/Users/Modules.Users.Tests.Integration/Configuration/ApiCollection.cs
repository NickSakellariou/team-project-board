namespace Modules.Users.Tests.Integration.Configuration;

/// <summary>
/// Shares one <see cref="UsersApiFactory"/> across every test class in this project.
/// </summary>
/// <remarks>One container per run, not per class. Tests run sequentially, which keeps Respawn safe.</remarks>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<UsersApiFactory>
{
    public const string Name = "Users API";
}
