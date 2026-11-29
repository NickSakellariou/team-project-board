namespace Modules.Projects.Tests.Integration.Contracts.Responses;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the user response body.</summary>
public sealed record UserResponse(string Id, string Email, string DisplayName, IReadOnlyList<string> Roles);
