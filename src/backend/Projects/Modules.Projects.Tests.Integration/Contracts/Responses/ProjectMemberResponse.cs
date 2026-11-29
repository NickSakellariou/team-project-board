namespace Modules.Projects.Tests.Integration.Contracts.Responses;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the project member response body.</summary>
public sealed record ProjectMemberResponse(
    string UserId,
    string Email,
    string DisplayName,
    string Role,
    DateTime JoinedAtUtc);
