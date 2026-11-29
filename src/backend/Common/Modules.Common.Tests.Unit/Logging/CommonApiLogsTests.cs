using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Modules.Common.API.Logging;

namespace Modules.Common.Tests.Unit.Logging;

/// <summary>
/// Pins the id, name, level and rendered message of every event in <see cref="CommonApiLogs"/>.
/// </summary>
/// <remarks>
/// Log events are a contract: dashboards use the id, alerts the level, queries the template.
/// </remarks>
public class CommonApiLogsTests
{
    private readonly FakeLogger _logger = new();

    [Fact]
    public void UnhandledException_IsEvent1000()
    {
        var exception = new InvalidOperationException("boom");

        _logger.UnhandledException(exception, "POST", "/api/users/register");

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(1_000, record.Id.Id);
        Assert.Equal(nameof(CommonApiLogs.UnhandledException), record.Id.Name);
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal("Unhandled exception while processing POST /api/users/register", record.Message);
        Assert.Same(exception, record.Exception);
    }

    /// <summary>Every event in the catalogue has a test above, found by its <c>&lt;EventName&gt;_</c> prefix.</summary>
    [Fact]
    public void EveryEvent_HasATest()
    {
        var eventNames = typeof(CommonApiLogs)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.GetCustomAttribute<LoggerMessageAttribute>() is not null)
            .Select(method => method.Name);

        var testNames = typeof(CommonApiLogsTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToList();

        var untested = eventNames
            .Where(name => !testNames.Exists(testName =>
                testName.StartsWith(name + "_", StringComparison.Ordinal)))
            .ToList();

        Assert.True(
            untested.Count == 0,
            $"These events have no test named <EventName>_...: {string.Join(", ", untested)}");
    }
}
