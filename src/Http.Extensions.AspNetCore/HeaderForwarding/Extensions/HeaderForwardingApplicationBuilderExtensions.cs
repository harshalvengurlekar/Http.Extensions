using Http.Extensions.Common;
using Http.Extensions.Exceptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Adds the header forwarding middleware.</summary>
public static class HeaderForwardingApplicationBuilderExtensions
{
    // Set by UseRouting. If a later version of ASP.NET Core renames it, only the check of the order stops working.
    private const string RoutingKey = "__EndpointRouteBuilder";

    /// <summary>Reads the headers to forward from each request.</summary>
    /// <remarks>
    /// <para>
    /// If the app calls <c>UseRouting()</c>, this must come after it. Otherwise, the rules on endpoints can't work.
    /// </para>
    /// <para>
    /// The headers are read when the request gets here. Middleware that adds or changes them, for example a correlation
    /// ID, must come before this, and middleware that calls HttpClients must come after it.
    /// </para>
    /// <para>The rules are checked when the app starts.</para>
    /// </remarks>
    /// <param name="app">The app to add to.</param>
    /// <returns>The same app, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="app"/> is null.</exception>
    /// <exception cref="HeaderForwardingConfigurationException">
    /// Header forwarding is not registered. Also thrown when the app starts, if a route template or header name is invalid,
    /// a rule is for a client without <c>AddHeaderForwarding()</c>, or there are rules on endpoints and this comes before
    /// <c>UseRouting()</c>.
    /// </exception>
    /// <example>
    /// <code>
    /// app.UseRouting();
    /// app.UseHttpHeaderForwarding();
    /// </code>
    /// </example>
    public static IApplicationBuilder UseHttpHeaderForwarding(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var services = app.ApplicationServices;

        var store = services.GetService<HeaderForwardingStore>()
            ?? throw new HeaderForwardingConfigurationException(ExceptionMessages.HeaderForwardingNotRegistered);

        var isRoutingAddedBefore = app.Properties.ContainsKey(RoutingKey);

        // The code in app.Use runs once, when the app starts. By then, all other middleware and endpoints are added.
        return app.Use(next =>
        {
            // If the app never calls UseRouting(), ASP.NET Core adds it at the start, and both of these are false.
            var isRoutingAdded = app.Properties.ContainsKey(RoutingKey);
            var isBeforeRouting = isRoutingAdded && !isRoutingAddedBefore;

            var options = services.GetRequiredService<IOptions<HeaderForwardingOptions>>().Value;
            var clients = services.GetServices<HeaderForwardingClient>();
            var endpoints = services.GetRequiredService<EndpointDataSource>().Endpoints;

            HeaderForwardingValidator.Validate(options, clients, endpoints, isBeforeRouting);

            var policyFactory = services.GetRequiredService<ParameterPolicyFactory>();
            return new HeaderForwardingMiddleware(next, store, options, policyFactory).InvokeAsync;
        });
    }
}
