using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Entities;
using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Tests.Unit.Entities;

/// <summary>
/// Covers the membership rules on <see cref="Project"/>.
/// </summary>
/// <remarks>The invariant under test: a project always keeps at least one owner.</remarks>
public class ProjectTests
{
    private const string OwnerId = "owner-1";
    private const string MemberId = "member-1";

    [Fact]
    public void Create_MakesTheCreatorItsOnlyOwner()
    {
        var project = Project.Create("Apollo", "To the moon", OwnerId);

        var owner = Assert.Single(project.Members);
        Assert.Equal(OwnerId, owner.UserId);
        Assert.Equal(ProjectRole.Owner, owner.Role);
        Assert.Equal(project.Id, owner.ProjectId);
    }

    [Fact]
    public void Create_AssignsADistinctId()
    {
        var first = Project.Create("Apollo", null, OwnerId);
        var second = Project.Create("Apollo", null, OwnerId);

        // Assigned here, not by the database, so the owner's membership can point at it.
        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void RoleOf_ReturnsNull_ForANonMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        Assert.Null(project.RoleOf("stranger"));
    }

    [Fact]
    public void RoleOf_IsCaseSensitive()
    {
        var project = Project.Create("Apollo", null, "Owner-1");

        // User ids are opaque; "owner-1" is someone else.
        Assert.Null(project.RoleOf("owner-1"));
    }

    [Fact]
    public void UpdateDetails_ReplacesTheNameAndDescription()
    {
        var project = Project.Create("Apollo", "Old", OwnerId);

        project.UpdateDetails("Artemis", null);

        Assert.Equal("Artemis", project.Name);
        Assert.Null(project.Description);
    }

    [Fact]
    public void AddMember_AddsThemWithTheRequestedRole()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        var result = project.AddMember(MemberId, ProjectRole.Member);

        Assert.True(result.IsSuccess);
        Assert.Equal(ProjectRole.Member, project.RoleOf(MemberId));
        Assert.Equal(2, project.Members.Count);
    }

    [Fact]
    public void AddMember_ReturnsAlreadyMember_WhenTheyAlreadyBelong()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var result = project.AddMember(MemberId, ProjectRole.Owner);

        Assert.True(result.IsError);
        Assert.Equal("Projects.AlreadyMember", result.FirstError.Code);
        Assert.Equal(ErrorType.Conflict, result.FirstError.Type);
    }

    [Fact]
    public void AddMember_LeavesTheExistingRoleAlone_WhenTheyAlreadyBelong()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        project.AddMember(MemberId, ProjectRole.Owner);

        // Re-adding must not double as a back-door promotion.
        Assert.Equal(ProjectRole.Member, project.RoleOf(MemberId));
        Assert.Equal(2, project.Members.Count);
    }

    [Fact]
    public void RemoveMember_RemovesThem_ForAMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var result = project.RemoveMember(MemberId);

        Assert.True(result.IsSuccess);
        Assert.Null(project.RoleOf(MemberId));
    }

    [Fact]
    public void RemoveMember_ReturnsMemberNotFound_ForANonMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        var result = project.RemoveMember("stranger");

        Assert.True(result.IsError);
        Assert.Equal("Projects.MemberNotFound", result.FirstError.Code);
        Assert.Equal(ErrorType.NotFound, result.FirstError.Type);
    }

    [Fact]
    public void RemoveMember_ReturnsLastOwner_ForTheOnlyOwner()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var result = project.RemoveMember(OwnerId);

        Assert.True(result.IsError);
        Assert.Equal("Projects.LastOwner", result.FirstError.Code);
        Assert.Equal(ProjectRole.Owner, project.RoleOf(OwnerId));
    }

    [Fact]
    public void RemoveMember_RemovesAnOwner_WhenAnotherOwnerRemains()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember("owner-2", ProjectRole.Owner);

        var result = project.RemoveMember(OwnerId);

        Assert.True(result.IsSuccess);
        Assert.Null(project.RoleOf(OwnerId));
    }

    [Fact]
    public void ChangeMemberRole_PromotesThem_ForAMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var result = project.ChangeMemberRole(MemberId, ProjectRole.Owner);

        Assert.True(result.IsSuccess);
        Assert.Equal(ProjectRole.Owner, project.RoleOf(MemberId));
    }

    [Fact]
    public void ChangeMemberRole_ReturnsLastOwner_WhenDemotingTheOnlyOwner()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var result = project.ChangeMemberRole(OwnerId, ProjectRole.Member);

        Assert.True(result.IsError);
        Assert.Equal("Projects.LastOwner", result.FirstError.Code);
        Assert.Equal(ErrorType.Conflict, result.FirstError.Type);
        Assert.Equal(ProjectRole.Owner, project.RoleOf(OwnerId));
    }

    [Fact]
    public void ChangeMemberRole_DemotesAnOwner_WhenAnotherOwnerRemains()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember("owner-2", ProjectRole.Owner);

        var result = project.ChangeMemberRole(OwnerId, ProjectRole.Member);

        Assert.True(result.IsSuccess);
        Assert.Equal(ProjectRole.Member, project.RoleOf(OwnerId));
    }

    [Fact]
    public void ChangeMemberRole_Succeeds_WhenTheOnlyOwnerStaysOwner()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        // Not a demotion, so the last-owner guard must not fire.
        var result = project.ChangeMemberRole(OwnerId, ProjectRole.Owner);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ChangeMemberRole_ReturnsMemberNotFound_ForANonMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        var result = project.ChangeMemberRole("stranger", ProjectRole.Owner);

        Assert.True(result.IsError);
        Assert.Equal("Projects.MemberNotFound", result.FirstError.Code);
    }

    [Fact]
    public void RemoveDeletedMember_RemovesThemAndPromotesNobody_ForAPlainMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember(MemberId, ProjectRole.Member);

        var promoted = project.RemoveDeletedMember(MemberId);

        Assert.Null(promoted);
        Assert.Null(project.RoleOf(MemberId));
        Assert.Equal(ProjectRole.Owner, project.RoleOf(OwnerId));
    }

    [Fact]
    public void RemoveDeletedMember_PromotesTheLongestStandingMember_WhenTheLastOwnerIsRemoved()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember("newer", ProjectRole.Member);
        project.AddMember("older", ProjectRole.Member);
        JoinedAt(project, "newer", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
        JoinedAt(project, "older", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        // Bypasses the last-owner rule: the owner's account is already gone.
        var promoted = project.RemoveDeletedMember(OwnerId);

        Assert.Equal("older", promoted?.UserId);
        Assert.Equal(ProjectRole.Owner, project.RoleOf("older"));
        Assert.Equal(ProjectRole.Member, project.RoleOf("newer"));
    }

    [Fact]
    public void RemoveDeletedMember_BreaksTheTieByUserId_WhenMembersJoinedTogether()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember("bravo", ProjectRole.Member);
        project.AddMember("alpha", ProjectRole.Member);

        // Same CreatedAtUtc (both default), so only the tie-break decides.
        var promoted = project.RemoveDeletedMember(OwnerId);

        Assert.Equal("alpha", promoted?.UserId);
    }

    [Fact]
    public void RemoveDeletedMember_PromotesNobody_WhenAnotherOwnerRemains()
    {
        var project = Project.Create("Apollo", null, OwnerId);
        project.AddMember("owner-2", ProjectRole.Owner);
        project.AddMember(MemberId, ProjectRole.Member);

        var promoted = project.RemoveDeletedMember(OwnerId);

        Assert.Null(promoted);
        Assert.Equal(ProjectRole.Member, project.RoleOf(MemberId));
    }

    [Fact]
    public void RemoveDeletedMember_LeavesTheProjectEmpty_ForItsOnlyMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        var promoted = project.RemoveDeletedMember(OwnerId);

        // Deleting the empty project is the handler's job, not the aggregate's.
        Assert.Null(promoted);
        Assert.Empty(project.Members);
    }

    [Fact]
    public void RemoveDeletedMember_ChangesNothing_ForANonMember()
    {
        var project = Project.Create("Apollo", null, OwnerId);

        var promoted = project.RemoveDeletedMember("stranger");

        Assert.Null(promoted);
        Assert.Single(project.Members);
    }

    private static void JoinedAt(Project project, string userId, DateTime joinedAtUtc) =>
        project.Members.Single(member => string.Equals(member.UserId, userId, StringComparison.Ordinal)).CreatedAtUtc = joinedAtUtc;
}
