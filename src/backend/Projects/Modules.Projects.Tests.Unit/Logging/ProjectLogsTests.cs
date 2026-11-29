using System.Reflection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Modules.Projects.Domain.Entities;
using Modules.Projects.Domain.Enums;
using Modules.Projects.Domain.Logging;

namespace Modules.Projects.Tests.Unit.Logging;

/// <summary>
/// Pins the id, name, level and rendered message of every event in <see cref="ProjectLogs"/>.
/// </summary>
/// <remarks>
/// Log events are a contract: dashboards use the id, alerts the level, queries the template.
/// </remarks>
public class ProjectLogsTests
{
    private const string CallerId = "owner-1";
    private const string MemberId = "member-1";

    private static readonly Guid ProjectId = Guid.Parse("6f1c2a52-5f0e-4d4b-9a51-3c1d7b0e8f21");

    private readonly FakeLogger _logger = new();

    [Fact]
    public void ProjectCreated_IsEvent11000()
    {
        _logger.ProjectCreated(ProjectId, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_000, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.ProjectCreated), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"Project {ProjectId} created by {CallerId}", record.Message);
    }

    [Fact]
    public void ProjectUpdated_IsEvent11001()
    {
        _logger.ProjectUpdated(ProjectId, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_001, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.ProjectUpdated), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"Project {ProjectId} updated by {CallerId}", record.Message);
    }

    [Fact]
    public void ProjectDeleted_IsEvent11002()
    {
        _logger.ProjectDeleted(ProjectId, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_002, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.ProjectDeleted), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"Project {ProjectId} deleted by {CallerId}", record.Message);
    }

    [Fact]
    public void MemberAdded_IsEvent11100()
    {
        _logger.MemberAdded(MemberId, ProjectId, ProjectRole.Member, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_100, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.MemberAdded), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"User {MemberId} added to project {ProjectId} as Member by {CallerId}", record.Message);
    }

    [Fact]
    public void MemberRemoved_IsEvent11101()
    {
        _logger.MemberRemoved(MemberId, ProjectId, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_101, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.MemberRemoved), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"User {MemberId} removed from project {ProjectId} by {CallerId}", record.Message);
    }

    [Fact]
    public void MemberRoleChanged_IsEvent11102()
    {
        _logger.MemberRoleChanged(MemberId, ProjectId, ProjectRole.Owner, CallerId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_102, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.MemberRoleChanged), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"User {MemberId} in project {ProjectId} changed to Owner by {CallerId}", record.Message);
    }

    [Fact]
    public void EmptyProjectDeleted_IsEvent11003()
    {
        _logger.EmptyProjectDeleted(ProjectId, MemberId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_003, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.EmptyProjectDeleted), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal(
            $"Deleted project {ProjectId}: its only member, {MemberId}, had their account deleted",
            record.Message);
    }

    [Fact]
    public void DeletedUserRemoved_IsEvent11103()
    {
        _logger.DeletedUserRemoved(MemberId, ProjectId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_103, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.DeletedUserRemoved), record.Id.Name);
        Assert.Equal(LogLevel.Information, record.Level);
        Assert.Equal($"Removed deleted user {MemberId} from project {ProjectId}", record.Message);
    }

    /// <summary>A Warning: ownership changed without anyone choosing it.</summary>
    [Fact]
    public void OwnerPromotedAfterUserDeletion_IsEvent11104AtWarning()
    {
        _logger.OwnerPromotedAfterUserDeletion(MemberId, ProjectId);

        var record = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(11_104, record.Id.Id);
        Assert.Equal(nameof(ProjectLogs.OwnerPromotedAfterUserDeletion), record.Id.Name);
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Equal(
            $"Promoted {MemberId} to Owner of project {ProjectId}: its last owner's account was deleted",
            record.Message);
    }

    /// <summary>Every event in the catalogue has a test above, found by its <c>&lt;EventName&gt;_</c> prefix.</summary>
    [Fact]
    public void EveryEvent_HasATest()
    {
        var eventNames = typeof(ProjectLogs)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.GetCustomAttribute<LoggerMessageAttribute>() is not null)
            .Select(method => method.Name);

        var testNames = typeof(ProjectLogsTests)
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
