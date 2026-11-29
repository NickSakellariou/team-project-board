namespace Modules.Projects.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the add-member request body.</summary>
public sealed record AddProjectMemberRequest(string UserId, string Role);
