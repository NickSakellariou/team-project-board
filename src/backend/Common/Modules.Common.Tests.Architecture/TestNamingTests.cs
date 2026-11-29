using System.Text.RegularExpressions;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// Asserts that every test in the solution is named <c>Action_Result_Condition</c>.
/// </summary>
/// <remarks>
/// <para>
/// The convention and its reasoning are in <c>docs/concepts/testing-strategy.md</c>. These
/// tests check its shape only — the part count, and which part holds the condition. Whether
/// the action really is the thing under test is left to review.
/// </para>
/// <para>
/// Why source files rather than reflection: the test projects are not referenced from here,
/// and referencing them would pull every test dependency (Testcontainers included) into the
/// one suite that is meant to run in a second with no Docker.
/// </para>
/// </remarks>
public class TestNamingTests
{
    // Why a word list rather than "anything": the condition is the only part with a fixed
    // opening, and that opening is what tells a condition apart from a result. The lookahead
    // makes each one a whole word, so "Invalidates" never reads as "In" + "validates".
    private static readonly Regex ConditionOpening = new(
        "^(When|With|Without|For|As|After|Before|At|Past|From|If|Once|Even|Unless|While|During|On|In)(?=[A-Z0-9]|$)",
        RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    private static readonly Regex TestMethod = new(
        @"\[(Fact|Theory)\b[^\]]*\](\s*\[[^\]]*\])*\s*public\s+(async\s+)?(Task|ValueTask|void)\s+(?<name>\w+)\s*\(",
        RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    private static readonly Regex PascalCasePart = new(
        "^[A-Z][A-Za-z0-9]*$",
        RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Every test is <c>Action_Result_Condition</c>, or <c>Action_Result</c> when the
    /// behaviour holds unconditionally.
    /// </summary>
    [Fact]
    public void TestNames_FollowActionResultCondition()
    {
        var violations = DiscoverTests()
            .Select(test => (test.File, test.Name, Problem: ProblemWith(test.Name)))
            .Where(test => test.Problem is not null)
            .Select(test => $"{test.Name} ({test.File}): {test.Problem}")
            .ToList();

        Assert.True(
            violations.Count == 0,
            $"{violations.Count} test names do not follow Action_Result_Condition:{Environment.NewLine}" +
            string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// The scan finds tests in every test project.
    /// </summary>
    /// <remarks>
    /// Guards the rule above: a scan that silently found nothing — a moved folder, a changed
    /// attribute — would pass it vacuously.
    /// </remarks>
    [Fact]
    public void TestScan_FindsTestsInEveryTestProject()
    {
        var projectsWithTests = DiscoverTests()
            .Select(test => test.Project)
            .ToHashSet(StringComparer.Ordinal);

        var projectsWithout = TestProjectDirectories()
            .Select(directory => directory.Name)
            .Where(project => !projectsWithTests.Contains(project))
            .ToList();

        Assert.True(
            projectsWithout.Count == 0,
            $"The scan found no tests in: {string.Join(", ", projectsWithout)}");
    }

    private static string? ProblemWith(string name)
    {
        var parts = name.Split('_');

        if (parts.Length is < 2 or > 3)
        {
            return $"has {parts.Length} part(s); expected Action_Result or Action_Result_Condition";
        }

        if (!parts.All(PascalCasePart.IsMatch))
        {
            return "every part must be non-empty PascalCase";
        }

        if (ConditionOpening.IsMatch(parts[1]))
        {
            return $"'{parts[1]}' reads as a condition; the result comes second and the condition last";
        }

        if (parts.Length == 3 && !ConditionOpening.IsMatch(parts[2]))
        {
            return $"'{parts[2]}' is not a condition (When/With/For/As/...); fold it into the result";
        }

        return null;
    }

    private static IEnumerable<(string Project, string File, string Name)> DiscoverTests() =>
        from project in TestProjectDirectories()
        from file in project.EnumerateFiles("*.cs", SearchOption.AllDirectories)
        where !IsBuildOutput(file)
        from Match match in TestMethod.Matches(File.ReadAllText(file.FullName))
        select (project.Name, file.Name, match.Groups["name"].Value);

    // Test projects are named *.Tests.<Kind> by convention, wherever they sit under
    // src/backend.
    private static IEnumerable<DirectoryInfo> TestProjectDirectories() =>
        BackendRoot()
            .EnumerateDirectories("*.Tests.*", SearchOption.AllDirectories)
            .Where(directory => directory.EnumerateFiles("*.csproj").Any());

    private static readonly char[] PathSeparators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private static bool IsBuildOutput(FileInfo file) =>
        file.FullName.Split(PathSeparators).Any(segment => segment is "bin" or "obj");

    // Walks up from the test binaries to the folder holding the solution file, so the scan
    // works the same from an IDE, the command line and CI.
    private static DirectoryInfo BackendRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (directory.EnumerateFiles("TeamProjectBoard.slnx").Any())
            {
                return directory;
            }
        }

        throw new InvalidOperationException(
            $"No TeamProjectBoard.slnx above {AppContext.BaseDirectory}; cannot find the test sources.");
    }
}
