using Microsoft.AspNetCore.Builder;

namespace Modules.Common.API.Abstractions;

/// <summary>
/// One HTTP endpoint, able to register its own route.
/// </summary>
/// <remarks>
/// Replaces controllers (ADR-0005). Found at startup, so a new route is just a new file.
/// </remarks>
public interface IApiEndpoint
{
    /// <summary>
    /// Registers this endpoint's route on the application.
    /// </summary>
    /// <param name="app">The application to map the route onto.</param>
    void MapEndpoint(WebApplication app);
}
