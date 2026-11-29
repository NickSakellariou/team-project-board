using System.Diagnostics.CodeAnalysis;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Modules.Common.Domain.Results;
using Modules.Common.Infrastructure.Configuration;
using Modules.Users.Domain.Authentication;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Enums;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Logging;
using Modules.Users.Infrastructure.Database;

namespace Modules.Users.Infrastructure.Authorization;

/// <summary>
/// Issues JWT access tokens and manages rotating refresh tokens.
/// </summary>
/// <remarks>See <c>docs/concepts/authentication-and-jwt.md</c>.</remarks>
internal sealed class AuthenticationService(
    UserManager<User> userManager,
    RoleManager<Role> roleManager,
    UsersDbContext dbContext,
    TokenValidationParameters tokenValidationParameters,
    IOptions<AuthConfiguration> authOptions,
    ILogger<AuthenticationService> logger) : IAuthenticationService
{
    /// <summary>The claim type carrying our user id, alongside the standard `sub`.</summary>
    internal const string UserIdClaimType = "userid";

    private readonly AuthConfiguration _auth = authOptions.Value;

    /// <inheritdoc />
    public async Task<Result<AuthenticationTokens>> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Why hash anyway: otherwise the response time reveals which emails exist.
            await VerifyPasswordAgainstDummyHashAsync(password);

            logger.LoginAttemptedForUnknownEmail(email);
            return UserErrors.InvalidCredentials();
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            logger.LoginAttemptedForLockedOutUser(user.Id);
            return UserErrors.LockedOut();
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            // Why: CheckPasswordAsync doesn't count failures, so without this lockout never triggers.
            await userManager.AccessFailedAsync(user);

            logger.LoginFailed(user.Id);
            return UserErrors.InvalidCredentials();
        }

        await userManager.ResetAccessFailedCountAsync(user);

        logger.UserSignedIn(user.Id);

        return await IssueTokensAsync(user, previousRefreshToken: null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<AuthenticationTokens>> RefreshAsync(
        string accessToken,
        string refreshToken,
        CancellationToken cancellationToken)
    {
        // The access token is expected to be expired; everything but its lifetime is validated.
        var principal = GetPrincipalFromExpiredToken(accessToken);
        if (principal is null)
        {
            return UserErrors.InvalidToken();
        }

        var jwtId = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var userId = principal.FindFirstValue(UserIdClaimType);

        if (string.IsNullOrEmpty(jwtId) || string.IsNullOrEmpty(userId))
        {
            return UserErrors.InvalidToken();
        }

        var storedToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(token => token.Token == refreshToken, cancellationToken);

        var validationError = await ValidateStoredTokenAsync(storedToken, jwtId, userId, cancellationToken);
        if (validationError is not null)
        {
            return validationError.Value;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return UserErrors.InvalidToken();
        }

        return await IssueTokensAsync(user, storedToken, cancellationToken);
    }

    // Turns RefreshToken.CanBeRedeemedBy's verdict into an error; logs, and on a replay cuts off the chain.
    private async Task<Error?> ValidateStoredTokenAsync(
        RefreshToken? storedToken,
        string jwtId,
        string userId,
        CancellationToken cancellationToken)
    {
        if (storedToken is null)
        {
            logger.RefreshTokenNotFound(userId);
            return UserErrors.InvalidToken();
        }

        switch (storedToken.CanBeRedeemedBy(jwtId, userId, DateTime.UtcNow))
        {
            case RefreshTokenRedemption.Allowed:
                return null;

            case RefreshTokenRedemption.Replayed:
                // Buggy client or stolen token: we can't tell, so end every session for the user.
                logger.RefreshTokenReplayDetected(storedToken.UserId);

                await InvalidateAllTokensForUserAsync(storedToken.UserId, cancellationToken);

                return UserErrors.InvalidToken();

            case RefreshTokenRedemption.WrongAccessToken:
                logger.RefreshTokenAccessTokenMismatch(userId);
                return UserErrors.InvalidToken();

            default:
                return UserErrors.InvalidToken();
        }
    }

    private async Task<AuthenticationTokens> IssueTokensAsync(
        User user,
        RefreshToken? previousRefreshToken,
        CancellationToken cancellationToken)
    {
        var jwtId = Guid.NewGuid().ToString();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(_auth.AccessTokenMinutes);

        var accessToken = await BuildAccessTokenAsync(user, jwtId, expiresAtUtc);

        // Rotation: spent, not deleted, so a replay is detectable.
        if (previousRefreshToken is not null)
        {
            previousRefreshToken.MarkUsed();
        }

        var refreshToken = new RefreshToken
        {
            Token = GenerateSecureToken(),
            JwtId = jwtId,
            UserId = user.Id,
            ExpiryDateUtc = DateTime.UtcNow.AddDays(_auth.RefreshTokenDays)
        };

        dbContext.RefreshTokens.Add(refreshToken);

        // One SaveChanges, so a crash can't leave the user with no valid refresh token.
        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthenticationTokens(accessToken, refreshToken.Token, expiresAtUtc);
    }

    private async Task<string> BuildAccessTokenAsync(User user, string jwtId, DateTime expiresAtUtc)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            // The refresh token row points at this id.
            new(JwtRegisteredClaimNames.Jti, jwtId),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            // Why our own id claim: the JWT handler remaps `sub` to a long URI claim type.
            new(UserIdClaimType, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id)
        };

        // Roles and their permission claims go in the token, so authorization needs no
        // database read. The cost: a permission change waits for the next access token.
        var roles = await userManager.GetRolesAsync(user);
        foreach (var roleName in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, roleName));

            var role = await roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                continue;
            }

            var roleClaims = await roleManager.GetClaimsAsync(role);
            claims.AddRange(roleClaims);
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_auth.Key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _auth.Issuer,
            audience: _auth.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [SuppressMessage("Security", "CA5404:Do not disable token validation checks",
        Justification = "Refresh only: the access token is expected to be expired. Signature, issuer, " +
                        "audience and algorithm are still checked, on a local clone of the parameters.")]
    private ClaimsPrincipal? GetPrincipalFromExpiredToken(string accessToken)
    {
        var parameters = tokenValidationParameters.Clone();
        parameters.ValidateLifetime = false;

        try
        {
            var principal = new JwtSecurityTokenHandler()
                .ValidateToken(accessToken, parameters, out var validatedToken);

            // Why pin the algorithm: blocks tokens re-signed with "none" or a weaker one.
            if (validatedToken is not JwtSecurityToken jwt ||
                !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return principal;
        }
        catch (SecurityTokenException exception)
        {
            logger.AccessTokenRejectedDuringRefresh(exception);
            return null;
        }
    }

    // Why a CSPRNG, not a Guid: a bearer credential must be unguessable, not just unique.
    private static string GenerateSecureToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private async Task InvalidateAllTokensForUserAsync(string userId, CancellationToken cancellationToken)
    {
        await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && !token.Invalidated)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.Invalidated, true),
                cancellationToken);
    }

    private Task VerifyPasswordAgainstDummyHashAsync(string password)
    {
        var dummy = new User { Id = Guid.Empty.ToString(), UserName = "unknown" };
        var hash = userManager.PasswordHasher.HashPassword(dummy, "not-a-real-password");

        userManager.PasswordHasher.VerifyHashedPassword(dummy, hash, password);

        return Task.CompletedTask;
    }
}
