namespace Modules.Users.Tests.Integration.Contracts.Responses;

// Why redeclared, not shared with the app: a breaking rename must fail these tests.

/// <summary>Mirrors the login and refresh response body.</summary>
public sealed record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc);
