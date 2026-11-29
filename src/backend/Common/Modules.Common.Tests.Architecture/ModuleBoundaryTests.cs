using NetArchTest.Rules;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// Asserts that the module boundaries described in <c>docs/adr/</c> actually hold.
/// </summary>
/// <remarks>See <c>docs/adr/0011-architecture-tests.md</c>.</remarks>
public class ModuleBoundaryTests
{
    private const string UsersNamespace = "Modules.Users";
    private const string UsersPublicApiNamespace = "Modules.Users.PublicApi";

    /// <summary>
    /// The Domain layer must not depend on infrastructure, features or the web.
    /// </summary>
    /// <remarks>
    /// Identity is the accepted exception, since User derives from IdentityUser (ADR-0008).
    /// </remarks>
    [Fact]
    public void UsersDomain_ShouldNotDependOnInfrastructureOrFeatures()
    {
        var result = Types.InAssembly(ModuleAssemblies.UsersDomain)
            .Should()
            .NotHaveDependencyOnAny(
                "Modules.Users.Infrastructure",
                "Modules.Users.Features",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore.Http",
                "Microsoft.AspNetCore.Builder")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>
    /// The PublicApi project must depend on nothing inside its own module.
    /// </summary>
    /// <remarks>
    /// The load-bearing rule: every module may reference PublicApi, so whatever it reaches,
    /// they all reach.
    /// </remarks>
    [Fact]
    public void UsersPublicApi_ShouldNotDependOnTheRestOfItsModule()
    {
        var result = Types.InAssembly(ModuleAssemblies.UsersPublicApi)
            .Should()
            .NotHaveDependencyOnAny(
                "Modules.Users.Domain",
                "Modules.Users.Infrastructure",
                "Modules.Users.Features",
                "Modules.Common")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>
    /// A module may only reach another module through its PublicApi.
    /// </summary>
    /// <remarks>Trivial with one module; in place for when Projects and Boards arrive.</remarks>
    [Fact]
    public void UsersModule_ShouldNotDependOnOtherModulesInternals()
    {
        string[] otherModuleInternals =
        [
            "Modules.Projects.Domain", "Modules.Projects.Infrastructure", "Modules.Projects.Features",
            "Modules.Boards.Domain", "Modules.Boards.Infrastructure", "Modules.Boards.Features",
            "Modules.Collaboration.Domain", "Modules.Collaboration.Infrastructure", "Modules.Collaboration.Features"
        ];

        var result = Types.InAssemblies(ModuleAssemblies.UsersModule)
            .Should()
            .NotHaveDependencyOnAny(otherModuleInternals)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Common.Domain must not depend on any module.</summary>
    [Fact]
    public void CommonProjects_ShouldNotDependOnAnyModule()
    {
        var result = Types.InAssembly(ModuleAssemblies.CommonDomain)
            .Should()
            .NotHaveDependencyOn(UsersNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>PublicApi contracts must be public, or no other module could use them.</summary>
    [Fact]
    public void UsersPublicApiTypes_ShouldBePublic()
    {
        var result = Types.InAssembly(ModuleAssemblies.UsersPublicApi)
            .That()
            .DoNotHaveNameEndingWith("AssemblyReference", StringComparison.Ordinal)
            .Should()
            .BePublic()
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>PublicApi holds at least one contract.</summary>
    /// <remarks>An empty PublicApi would pass every rule above vacuously.</remarks>
    [Fact]
    public void UsersPublicApi_ShouldExposeAtLeastOneContract()
    {
        var contractTypes = Types.InAssembly(ModuleAssemblies.UsersPublicApi)
            .That()
            .ResideInNamespaceStartingWith(UsersPublicApiNamespace)
            .And()
            .AreInterfaces()
            .GetTypes();

        Assert.NotEmpty(contractTypes);
    }

    private static string FormatFailure(TestResult result) =>
        result.IsSuccessful
            ? string.Empty
            : $"Offending types: {string.Join(", ", result.FailingTypeNames ?? [])}";
}
