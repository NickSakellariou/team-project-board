namespace Modules.Projects.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the change-role request body.</summary>
public sealed record UpdateProjectMemberRoleRequest(string Role);
