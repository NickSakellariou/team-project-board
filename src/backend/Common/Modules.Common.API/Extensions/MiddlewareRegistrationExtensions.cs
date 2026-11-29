using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Modules.Common.API.Abstractions;

namespace Modules.Common.API.Extensions;

/// <summary>
/// Applies every module's <see cref="IModuleMiddlewareConfigurator"/>.
/// </summary>
public static class MiddlewareRegistrationExtensions
{
    /// <summary>
    /// Adds each registered module's middleware to the pipeline, in registration order.
    /// </summary>
    /// <param name="app">The application's pipeline builder.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IApplicationBuilder UseModuleMiddlewares(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        foreach (var configurator in app.ApplicationServices.GetServices<IModuleMiddlewareConfigurator>())
        {
            configurator.Configure(app);
        }

        return app;
    }
}
