namespace Modules.Users.Tests.Integration.Contracts.Requests;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the refresh endpoint's request body.</summary>
public sealed record RefreshTokenRequest(string AccessToken, string RefreshToken);
