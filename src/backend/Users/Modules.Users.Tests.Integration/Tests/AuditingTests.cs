using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Users.Domain.Tokens;
using Modules.Users.Infrastructure.Database;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts;

namespace Modules.Users.Tests.Integration.Tests;

/// <summary>
/// Verifies that <c>AuditableInterceptor</c> stamps the audit columns as rows are saved.
/// </summary>
/// <remarks>
/// No endpoint returns these columns, so nothing else would notice them break. Needs a real
/// database: what matters is the SQL that reaches Postgres.
/// </remarks>
public class AuditingTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task SaveChanges_StampsCreatedButNotUpdated_WhenARowIsInserted()
    {
        var user = await RegisterAsync();
        await LoginAsync();

        var token = await TheOnlyRefreshTokenFor(user.Id);

        Assert.NotEqual(default, token.CreatedAtUtc);
        // Null, not CreatedAtUtc, so "never updated" stays visible.
        Assert.Null(token.UpdatedAtUtc);
    }

    [Fact]
    public async Task SaveChanges_StampsUpdatedAndKeepsCreated_WhenARowIsUpdated()
    {
        var user = await RegisterAsync();
        var tokens = await LoginAsync();

        var beforeRefresh = await TheOnlyRefreshTokenFor(user.Id);

        // Rotation updates the row just inserted.
        var response = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        response.EnsureSuccessStatusCode();

        var afterRefresh = await RefreshTokenByValue(tokens.RefreshToken);

        Assert.True(afterRefresh.Used);
        Assert.NotNull(afterRefresh.UpdatedAtUtc);

        // The point of this test: the UPDATE must not overwrite the creation time.
        Assert.Equal(beforeRefresh.CreatedAtUtc, afterRefresh.CreatedAtUtc);
    }

    [Fact]
    public async Task SaveChanges_StoresTimestampsInUtc()
    {
        var user = await RegisterAsync();
        await LoginAsync();

        var token = await TheOnlyRefreshTokenFor(user.Id);

        // The container's local time zone is arbitrary.
        Assert.Equal(DateTimeKind.Utc, token.CreatedAtUtc.Kind);
        Assert.InRange(token.CreatedAtUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
    }

    private async Task<RefreshToken> TheOnlyRefreshTokenFor(string userId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<UsersDbContext>();

        return await dbContext.RefreshTokens
            .AsNoTracking()
            .SingleAsync(token => token.UserId == userId);
    }

    private async Task<RefreshToken> RefreshTokenByValue(string value)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<UsersDbContext>();

        return await dbContext.RefreshTokens
            .AsNoTracking()
            .SingleAsync(token => token.Token == value);
    }
}
