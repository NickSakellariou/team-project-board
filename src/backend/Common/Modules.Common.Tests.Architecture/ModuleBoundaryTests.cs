using NetArchTest.Rules;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// Asserts that the module boundaries described in <c>docs/adr/</c> actually hold.
/// </summary>
/// <remarks>
/// Each rule runs once per module in <see cref="ModuleAssemblies.Modules"/>. See
/// <c>docs/adr/0011-architecture-tests.md</c>.
/// </remarks>
public class ModuleBoundaryTests
{
    // Modules planned but not built yet, so a premature reference fails too.
    private static readonly string[] PlannedModuleInternals =
    [
        "Modules.Boards.Domain", "Modules.Boards.Infrastructure", "Modules.Boards.Features",
        "Modules.Collaboration.Domain", "Modules.Collaboration.Infrastructure", "Modules.Collaboration.Features"
    ];

    public static TheoryData<string> ModuleNames => new(ModuleAssemblies.Modules.Keys);

    /// <summary>
    /// The Domain layer must not depend on infrastructure, features or the web.
    /// </summary>
    /// <remarks>
    /// Identity is the accepted exception, since User derives from IdentityUser (ADR-0008).
    /// </remarks>
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Domain_ShouldNotDependOnInfrastructureOrFeatures(string moduleName)
    {
        var module = ModuleAssemblies.Modules[moduleName];

        var result = Types.InAssembly(module.Domain)
            .Should()
            .NotHaveDependencyOnAny(
                $"{module.Namespace}.Infrastructure",
                $"{module.Namespace}.Features",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore.Http",
                "Microsoft.AspNetCore.Builder")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>
    /// The PublicApi project must depend on nothing inside its own module, nor on Common.
    /// </summary>
    /// <remarks>
    /// The load-bearing rule: every module may reference PublicApi, so whatever it reaches,
    /// they all reach.
    /// </remarks>
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void PublicApi_ShouldNotDependOnTheRestOfItsModule(string moduleName)
    {
        var module = ModuleAssemblies.Modules[moduleName];

        var result = Types.InAssembly(module.PublicApi)
            .Should()
            .NotHaveDependencyOnAny([.. module.InternalNamespaces, "Modules.Common"])
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>
    /// A module may only reach another module through its PublicApi.
    /// </summary>
    /// <remarks>Projects calls Users, so this is the rule that keeps that call honest.</remarks>
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_ShouldNotDependOnOtherModulesInternals(string moduleName)
    {
        var module = ModuleAssemblies.Modules[moduleName];

        string[] otherModuleInternals =
        [
            .. ModuleAssemblies.Modules.Values
                .Where(other => other != module)
                .SelectMany(other => other.InternalNamespaces),
            .. PlannedModuleInternals
        ];

        var result = Types.InAssemblies(module.All)
            .Should()
            .NotHaveDependencyOnAny(otherModuleInternals)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Common.Domain must not depend on any module.</summary>
    [Fact]
    public void CommonDomain_ShouldNotDependOnAnyModule()
    {
        var result = Types.InAssembly(ModuleAssemblies.CommonDomain)
            .Should()
            .NotHaveDependencyOnAny([.. ModuleAssemblies.Modules.Values.Select(module => module.Namespace)])
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>PublicApi contracts must be public, or no other module could use them.</summary>
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void PublicApiTypes_ShouldBePublic(string moduleName)
    {
        var result = Types.InAssembly(ModuleAssemblies.Modules[moduleName].PublicApi)
            .That()
            .DoNotHaveNameEndingWith("AssemblyReference", StringComparison.Ordinal)
            .Should()
            .BePublic()
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>PublicApi holds at least one contract.</summary>
    /// <remarks>An empty PublicApi would pass every rule above vacuously.</remarks>
    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void PublicApi_ShouldExposeAtLeastOneContract(string moduleName)
    {
        var module = ModuleAssemblies.Modules[moduleName];

        var contractTypes = Types.InAssembly(module.PublicApi)
            .That()
            .ResideInNamespaceStartingWith($"{module.Namespace}.PublicApi")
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
