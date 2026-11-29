namespace Modules.Projects.Features.Features.Shared.Routes;

/// <summary>
/// Every route the Projects module serves.
/// </summary>
/// <remarks>The one exception to self-contained slices, so routes stay consistent.</remarks>
internal static class RouteConsts
{
    /// <summary>The prefix every route here shares; the tracing middleware filters on it.</summary>
    internal const string BasePath = "/api/projects";

    // Why :guid: a malformed id is a 404 from routing instead of a binding error.
    private const string ById = $"{BasePath}/{{projectId:guid}}";

    /// <summary>POST — create a project. Any signed-in user.</summary>
    internal const string Create = BasePath;

    /// <summary>GET — the projects the caller belongs to.</summary>
    internal const string List = BasePath;

    /// <summary>GET — one project. Members only.</summary>
    internal const string GetById = ById;

    /// <summary>PUT — rename or redescribe a project. Owners only.</summary>
    internal const string Update = ById;

    /// <summary>DELETE — remove a project and its memberships. Owners only.</summary>
    internal const string Delete = ById;

    /// <summary>GET — list members. POST — add one (owners only).</summary>
    internal const string Members = $"{ById}/members";

    /// <summary>DELETE — remove a member. Owners, or the member themselves.</summary>
    internal const string Member = $"{Members}/{{userId}}";

    /// <summary>PUT — change a member's role. Owners only.</summary>
    internal const string MemberRole = $"{Member}/role";

    /// <summary>The Swagger tag grouping these endpoints.</summary>
    internal const string Tag = "Projects";
}
