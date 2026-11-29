using System.Reflection;

namespace Modules.Users.Domain;

/// <summary>
/// A handle on this project's assembly.
/// </summary>
/// <remarks>Compiler-checked, unlike <c>Assembly.Load("...")</c>, which silently finds nothing after a rename.</remarks>
public static class AssemblyReference
{
    /// <summary>Gets the assembly containing the Users domain.</summary>
    public static Assembly Assembly { get; } = typeof(AssemblyReference).Assembly;
}
