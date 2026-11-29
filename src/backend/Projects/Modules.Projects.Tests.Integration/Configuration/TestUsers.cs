namespace Modules.Projects.Tests.Integration.Configuration;

/// <summary>
/// Credentials the seeded test environment provides.
/// </summary>
internal static class TestUsers
{
    internal const string AdminEmail = "admin@tests.local";
    internal const string AdminPassword = "Admin123!";
    internal const string Password = "Password1";
}

/// <summary>A registered, signed-in user a test can act as.</summary>
/// <param name="Id">Their user id.</param>
/// <param name="AccessToken">A valid access token for them.</param>
public sealed record SignedInUser(string Id, string AccessToken);
