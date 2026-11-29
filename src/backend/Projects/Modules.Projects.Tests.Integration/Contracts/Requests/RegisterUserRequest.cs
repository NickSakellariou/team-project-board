namespace Modules.Projects.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the register endpoint's request body.</summary>
public sealed record RegisterUserRequest(string Email, string Password, string DisplayName);
