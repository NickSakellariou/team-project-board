namespace Modules.Projects.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the login endpoint's request body.</summary>
public sealed record LoginUserRequest(string Email, string Password);
