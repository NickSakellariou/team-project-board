using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// Asserts the rules that hold across every log catalogue at once.
/// </summary>
/// <remarks>
/// Event ids share one number line across the solution, and only this class sees every
/// catalogue. Allocation: <c>docs/log-event-ids.md</c>.
/// </remarks>
public class LogCatalogueTests
{
    /// <summary>A catalogue must declare the range it owns.</summary>
    /// <remarks>Without one, a catalogue would silently skip every rule below.</remarks>
    [Fact]
    public void EveryCatalogue_DeclaresItsRange()
    {
        var withoutRange = LogCatalogues
            .Where(catalogue => RangeOf(catalogue) is null)
            .Select(catalogue => catalogue.FullName)
            .ToList();

        Assert.True(
            withoutRange.Count == 0,
            "These catalogues declare no EventIdRangeStart/EventIdRangeEnd: " +
            string.Join(", ", withoutRange));
    }

    /// <summary>Two catalogues must not claim overlapping ranges.</summary>
    [Fact]
    public void CatalogueRanges_DoNotOverlap()
    {
        var ranges = LogCatalogues
            .Select(catalogue => (Name: catalogue.Name, Range: RangeOf(catalogue)))
            .Where(entry => entry.Range is not null)
            .Select(entry => (entry.Name, Start: entry.Range!.Value.Start, End: entry.Range.Value.End))
            .OrderBy(entry => entry.Start)
            .ToList();

        var overlaps = new List<string>();

        for (var index = 1; index < ranges.Count; index++)
        {
            var previous = ranges[index - 1];
            var current = ranges[index];

            if (current.Start <= previous.End)
            {
                overlaps.Add(
                    $"{previous.Name} ({previous.Start}-{previous.End}) and " +
                    $"{current.Name} ({current.Start}-{current.End})");
            }
        }

        Assert.True(overlaps.Count == 0, $"Overlapping event id ranges: {string.Join("; ", overlaps)}");
    }

    /// <summary>A catalogue must declare a start that is not after its end.</summary>
    [Fact]
    public void CatalogueRanges_AreNotInverted()
    {
        var inverted = LogCatalogues
            .Select(catalogue => (catalogue.Name, Range: RangeOf(catalogue)))
            .Where(entry => entry.Range is not null && entry.Range.Value.Start > entry.Range.Value.End)
            .Select(entry => $"{entry.Name} ({entry.Range!.Value.Start}-{entry.Range.Value.End})")
            .ToList();

        Assert.True(inverted.Count == 0, $"Inverted event id ranges: {string.Join(", ", inverted)}");
    }

    /// <summary>Every event id sits inside its own catalogue's range.</summary>
    /// <remarks>Catches a declaration copied from another catalogue with its id unchanged.</remarks>
    [Fact]
    public void EveryEventId_IsInsideItsCataloguesRange()
    {
        var outOfRange = LogEvents
            .Where(logEvent => logEvent.Range is not null &&
                               (logEvent.EventId < logEvent.Range.Value.Start ||
                                logEvent.EventId > logEvent.Range.Value.End))
            .Select(logEvent =>
                $"{logEvent.Catalogue}.{logEvent.Method} = {logEvent.EventId.ToString(CultureInfo.InvariantCulture)} " +
                $"(range {logEvent.Range!.Value.Start}-{logEvent.Range.Value.End})")
            .ToList();

        Assert.True(outOfRange.Count == 0, $"Event ids outside their range: {string.Join(", ", outOfRange)}");
    }

    /// <summary>No two events anywhere share an id.</summary>
    /// <remarks>A shared id silently merges two events on every dashboard filtered by it.</remarks>
    [Fact]
    public void EveryEventId_IsUniqueAcrossTheSolution()
    {
        var duplicates = LogEvents
            .GroupBy(logEvent => logEvent.EventId)
            .Where(group => group.Count() > 1)
            .Select(group =>
                $"{group.Key.ToString(CultureInfo.InvariantCulture)}: " +
                string.Join(" and ", group.Select(logEvent => $"{logEvent.Catalogue}.{logEvent.Method}")))
            .ToList();

        Assert.True(duplicates.Count == 0, $"Duplicate event ids: {string.Join("; ", duplicates)}");
    }

    /// <summary>Message templates use PascalCase placeholders.</summary>
    /// <remarks>Placeholders are log-store fields: <c>{UserId}</c> and <c>{userId}</c> would be two columns.</remarks>
    [Fact]
    public void EveryMessageTemplate_UsesPascalCasePlaceholders()
    {
        var offenders = LogEvents
            .SelectMany(logEvent => PlaceholderPattern
                .Matches(logEvent.Message)
                .Select(match => match.Groups["placeholder"].Value)
                .Where(placeholder => !char.IsUpper(placeholder[0]))
                .Select(placeholder => $"{logEvent.Catalogue}.{logEvent.Method}: {{{placeholder}}}"))
            .ToList();

        Assert.True(offenders.Count == 0, $"Placeholders that are not PascalCase: {string.Join(", ", offenders)}");
    }

    /// <summary>An event declares its level rather than taking one from its caller.</summary>
    /// <remarks>Otherwise one id could arrive at different levels, and no alert could rely on it.</remarks>
    [Fact]
    public void EveryEvent_DeclaresItsLevel()
    {
        var withoutLevel = LogEvents
            .Where(logEvent => logEvent.Level is null)
            .Select(logEvent => $"{logEvent.Catalogue}.{logEvent.Method}")
            .ToList();

        Assert.True(withoutLevel.Count == 0, $"Events with no declared level: {string.Join(", ", withoutLevel)}");
    }

    /// <summary>Catalogue classes must be named <c>*Logs</c>, so the rules above find them.</summary>
    [Fact]
    public void EveryEvent_IsDeclaredInACatalogue()
    {
        var strays = CatalogueAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Any(method => method.GetCustomAttribute<LoggerMessageAttribute>() is not null))
            .Where(type => !type.Name.EndsWith("Logs", StringComparison.Ordinal))
            .Select(type => type.FullName)
            .ToList();

        Assert.True(
            strays.Count == 0,
            $"These types declare log events but are not named *Logs: {string.Join(", ", strays)}");
    }

    /// <summary>Confirms the rules above are not passing because they found nothing.</summary>
    [Fact]
    public void TheCatalogues_AreDiscovered()
    {
        Assert.NotEmpty(LogCatalogues);
        Assert.NotEmpty(LogEvents);
    }

    // Discovery

    private static readonly Regex PlaceholderPattern = new(
        @"\{(?<placeholder>\w+)[:,}]",
        RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    // Every assembly allowed to declare log events. A new module adds its own here.
    private static readonly Assembly[] CatalogueAssemblies =
    [
        typeof(Common.API.Logging.CommonApiLogs).Assembly,
        typeof(Common.Application.Logging.CommonApplicationLogs).Assembly,
        typeof(Common.Infrastructure.Logging.CommonInfrastructureLogs).Assembly,
        typeof(global::TeamProjectBoard.Host.Logging.HostLogs).Assembly,
        ModuleAssemblies.UsersDomain,
        ModuleAssemblies.UsersFeatures,
        ModuleAssemblies.UsersInfrastructure,
        ModuleAssemblies.ProjectsDomain,
        ModuleAssemblies.ProjectsFeatures,
        ModuleAssemblies.ProjectsInfrastructure
    ];

    private static readonly Type[] LogCatalogues = [.. CatalogueAssemblies
        .Distinct()
        .SelectMany(assembly => assembly.GetTypes())
        .Where(type => type.IsClass && type.IsAbstract && type.IsSealed)
        .Where(type => type.Name.EndsWith("Logs", StringComparison.Ordinal))
        .OrderBy(type => type.FullName, StringComparer.Ordinal)];

    private static readonly LogEvent[] LogEvents = [.. LogCatalogues
        .SelectMany(catalogue => catalogue
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Select(method => (Method: method, Attribute: method.GetCustomAttribute<LoggerMessageAttribute>()))
            .Where(entry => entry.Attribute is not null)
            .Select(entry => new LogEvent(
                catalogue.Name,
                entry.Method.Name,
                entry.Attribute!.EventId,
                DeclaredLevel(entry.Attribute),
                entry.Attribute.Message ?? string.Empty,
                RangeOf(catalogue))))];

    // An unset Level is stored as (LogLevel)(-1), which is not a defined enum member.
    private static LogLevel? DeclaredLevel(LoggerMessageAttribute attribute) =>
        Enum.IsDefined(attribute.Level) ? attribute.Level : null;

    private static (int Start, int End)? RangeOf(Type catalogue)
    {
        var start = ConstantOf(catalogue, "EventIdRangeStart");
        var end = ConstantOf(catalogue, "EventIdRangeEnd");

        return start is null || end is null ? null : (start.Value, end.Value);
    }

    private static int? ConstantOf(Type catalogue, string name) =>
        catalogue.GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue() as int?;

    private sealed record LogEvent(
        string Catalogue,
        string Method,
        int EventId,
        LogLevel? Level,
        string Message,
        (int Start, int End)? Range);
}
