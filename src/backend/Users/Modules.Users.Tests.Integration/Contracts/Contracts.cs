namespace Modules.Users.Tests.Integration.Contracts;

// Why redeclared: shared types would let a breaking rename pass both sides at once.

/// <summary>Mirrors the register endpoint's request body.</summary>
public sealed record RegisterUserRequest(string Email, string Password, string DisplayName);

/// <summary>Mirrors the login endpoint's request body.</summary>
public sealed record LoginUserRequest(string Email, string Password);

/// <summary>Mirrors the refresh endpoint's request body.</summary>
public sealed record RefreshTokenRequest(string AccessToken, string RefreshToken);

/// <summary>Mirrors the role endpoint's request body.</summary>
public sealed record UpdateUserRoleRequest(string Role);

/// <summary>Mirrors the update endpoint's request body.</summary>
public sealed record UpdateUserRequest(string DisplayName);

/// <summary>Mirrors the user response body.</summary>
public sealed record UserResponse(string Id, string Email, string DisplayName, IReadOnlyList<string> Roles);

/// <summary>Mirrors the login and refresh response body.</summary>
public sealed record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAtUtc);
