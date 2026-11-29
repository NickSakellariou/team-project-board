namespace Modules.Projects.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the create-project request body.</summary>
public sealed record CreateProjectRequest(string Name, string? Description);
