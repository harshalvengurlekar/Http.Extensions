namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>The rules for which request headers are forwarded to which HttpClients.</summary>
/// <remarks>
/// All rules that apply to a request are combined. They are checked when the app starts, and a mistake throws
/// <see cref="Http.Extensions.Exceptions.HeaderForwardingConfigurationException"/>.
/// </remarks>
/// <example>
/// <code>
/// builder.Services.AddHttpHeaderForwarding(options =>
/// {
///     options.Global("X-Correlation-ID");
///     options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id");
/// });
/// </code>
/// </example>
public sealed class HeaderForwardingOptions
{
    internal List<HeaderForwardingRule> Rules { get; } = [];

    /// <summary>Forwards headers from every request to every client that has <c>AddHeaderForwarding()</c>.</summary>
    /// <param name="headerNames">The header names.</param>
    /// <exception cref="ArgumentNullException"><paramref name="headerNames"/> is null.</exception>
    /// <example>
    /// <code>
    /// options.Global("X-Correlation-ID");
    /// </code>
    /// </example>
    public void Global(params string[] headerNames)
    {
        ArgumentNullException.ThrowIfNull(headerNames);
        Rules.Add(new HeaderForwardingRule(headerNames));
    }

    /// <summary>Starts a rule for the requests whose path matches a route template.</summary>
    /// <remarks>
    /// The template has the syntax of ASP.NET Core routes, such as <c>v1/orders/{orderId:int}</c> or
    /// <c>v1/shipping/{**path}</c>. The leading <c>/</c> is optional, and the case is ignored. The rule is complete once
    /// <see cref="HeaderForwardingClientBuilder.Headers"/> is called.
    /// </remarks>
    /// <param name="routeTemplate">The route template.</param>
    /// <returns>A builder to choose the client with.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="routeTemplate"/> is null.</exception>
    /// <example>
    /// <code>
    /// options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id", "X-User-Id");
    /// </code>
    /// </example>
    public HeaderForwardingRouteBuilder ForRoute(string routeTemplate)
    {
        ArgumentNullException.ThrowIfNull(routeTemplate);
        return new HeaderForwardingRouteBuilder(this, routeTemplate);
    }
}
