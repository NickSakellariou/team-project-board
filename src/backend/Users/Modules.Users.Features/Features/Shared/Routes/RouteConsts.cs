namespace Modules.Users.Features.Features.Shared.Routes;

/// <summary>
/// Every route the Users module serves.
/// </summary>
/// <remarks>The one exception to self-contained slices, so routes stay consistent.</remarks>
internal static class RouteConsts
{
    /// <summary>The prefix every route here shares; the tracing middleware filters on it.</summary>
    internal const string BasePath = "/api/users";

    /// <summary>POST — create an account.</summary>
    internal const string Register = $"{BasePath}/register";

    /// <summary>POST — exchange credentials for a token pair.</summary>
    internal const string Login = $"{BasePath}/login";

    /// <summary>POST — exchange an expired token pair for a fresh one.</summary>
    internal const string Refresh = $"{BasePath}/refresh";

    /// <summary>GET — the caller's own details.</summary>
    internal const string Me = $"{BasePath}/me";

    /// <summary>GET — any user's details. Requires users:read.</summary>
    internal const string GetById = $"{BasePath}/{{userId}}";

    /// <summary>PUT — update a user's profile. Requires users:update.</summary>
    internal const string Update = $"{BasePath}/{{userId}}";

    /// <summary>DELETE — remove a user. Requires users:delete.</summary>
    internal const string Delete = $"{BasePath}/{{userId}}";

    /// <summary>PUT — change a user's system role. Requires users:update.</summary>
    internal const string UpdateRole = $"{BasePath}/{{userId}}/role";

    /// <summary>The Swagger tag grouping these endpoints.</summary>
    internal const string Tag = "Users";
}
