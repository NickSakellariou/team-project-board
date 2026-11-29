using Modules.Common.API.Abstractions;
using Modules.Common.Domain.Events;
using Modules.Common.Domain.Handlers;
using NetArchTest.Rules;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// Asserts the naming and visibility conventions that the startup assembly scans rely on.
/// </summary>
/// <remarks>
/// Registration is by reflection, so a misnamed class silently isn't wired up. These make it a build failure.
/// </remarks>
public class ConventionTests
{
    /// <summary>Endpoint classes must be named <c>*Endpoint</c>.</summary>
    [Fact]
    public void ApiEndpoints_ShouldEndInEndpoint()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IApiEndpoint))
            .Should()
            .HaveNameEndingWith("Endpoint", StringComparison.Ordinal)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Handler classes must be named <c>*Handler</c>.</summary>
    [Fact]
    public void Handlers_ShouldEndInHandler()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IHandler))
            .And()
            .AreClasses()
            .Should()
            .HaveNameEndingWith("Handler", StringComparison.Ordinal)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Handler implementations must be sealed: use cases don't inherit from each other.</summary>
    [Fact]
    public void Handlers_ShouldBeSealed()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IHandler))
            .And()
            .AreClasses()
            .Should()
            .BeSealed()
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Handler implementations must not be public, or other modules could bypass PublicApi.</summary>
    [Fact]
    public void Handlers_ShouldNotBePublic()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IHandler))
            .And()
            .AreClasses()
            .Should()
            .NotBePublic()
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Slices live in <c>Features/&lt;UseCase&gt;/</c>, one folder per use case, as in the modular-monolith template.</summary>
    /// <remarks>Catches a slice dropped at the project root or nested in another slice's folder.</remarks>
    [Fact]
    public void Slices_ShouldResideInAUseCaseFolderUnderFeatures()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IApiEndpoint))
            .Or()
            .ImplementInterface(typeof(IHandler))
            .Or()
            .ImplementInterface(typeof(IEventHandler))
            .Should()
            .ResideInNamespaceMatching(@"^Modules\.\w+\.Features\.Features\.\w+$")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>A module API is a facade over handler-only slices; it never touches the database itself.</summary>
    /// <remarks>Keeps cross-module calls built like HTTP ones, as in the modular-monolith template.</remarks>
    [Fact]
    public void ModuleApis_ShouldNotUseTheDatabase()
    {
        var result = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ResideInNamespaceEndingWith(".InternalApi")
            .Or()
            .ResideInNamespaceEndingWith(".InternalApi.Decorators")
            .Should()
            .NotHaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Modules.Users.Infrastructure", "Modules.Projects.Infrastructure")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailure(result));
    }

    /// <summary>Every slice with an endpoint must have a handler.</summary>
    [Fact]
    public void EveryEndpoint_ShouldHaveAMatchingHandler()
    {
        var endpointSlices = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IApiEndpoint))
            .GetTypes()
            .Select(type => type.Name.Replace("Endpoint", string.Empty, StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        var handlerSlices = Types.InAssemblies(ModuleAssemblies.AllFeatures)
            .That()
            .ImplementInterface(typeof(IHandler))
            .And()
            .AreClasses()
            .GetTypes()
            .Select(type => type.Name.Replace("Handler", string.Empty, StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);

        var endpointsWithoutHandlers = endpointSlices.Except(handlerSlices, StringComparer.Ordinal).ToList();

        Assert.True(
            endpointsWithoutHandlers.Count == 0,
            $"These endpoints have no matching handler: {string.Join(", ", endpointsWithoutHandlers)}");
    }

    private static string FormatFailure(TestResult result) =>
        result.IsSuccessful
            ? string.Empty
            : $"Offending types: {string.Join(", ", result.FailingTypeNames ?? [])}";
}
