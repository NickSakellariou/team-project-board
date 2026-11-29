using Microsoft.AspNetCore.Builder;

namespace Modules.Common.API.Abstractions;

/// <summary>
/// Adds one module's middleware to the request pipeline.
/// </summary>
/// <remarks>
/// Lets a module own its middleware (e.g. tracing) without <c>Program.cs</c> knowing it.
/// Applied by <c>UseModuleMiddlewares</c>.
/// </remarks>
public interface IModuleMiddlewareConfigurator
{
    /// <summary>
    /// Adds this module's middleware.
    /// </summary>
    /// <param name="app">The application's pipeline builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    IApplicationBuilder Configure(IApplicationBuilder app);
}
