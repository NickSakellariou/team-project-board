namespace Modules.Projects.Tests.Integration.Contracts.Responses;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the project response body.</summary>
public sealed record ProjectResponse(Guid Id, string Name, string? Description, string Role, DateTime CreatedAtUtc);
