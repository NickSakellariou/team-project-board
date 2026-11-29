using System.Reflection;

namespace Modules.Projects.Domain;

/// <summary>
/// A handle on this project's assembly, for the architecture tests.
/// </summary>
public static class AssemblyReference
{
    /// <summary>Gets the assembly containing the Projects domain.</summary>
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
