namespace Http.Extensions.AspNetCore.HeaderForwarding;

/// <summary>Chooses the headers of a route rule. Created by <see cref="HeaderForwardingRouteBuilder.ToClient(string)"/>.</summary>
/// <example>
/// <code>
/// options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id");
/// </code>
/// </example>
public sealed class HeaderForwardingClientBuilder
{
    private readonly HeaderForwardingOptions _options;
    private readonly string _routeTemplate;
    private readonly string _clientName;

    internal HeaderForwardingClientBuilder(HeaderForwardingOptions options, string routeTemplate, string clientName)
    {
        _options = options;
        _routeTemplate = routeTemplate;
        _clientName = clientName;
    }

    /// <summary>Chooses the headers to forward, and completes the rule.</summary>
    /// <param name="headerNames">The header names.</param>
    /// <exception cref="ArgumentNullException"><paramref name="headerNames"/> is null.</exception>
    /// <example>
    /// <code>
    /// options.ForRoute("v1/orders/{orderId}").ToClient("PaymentsApi").Headers("X-Tenant-Id", "X-User-Id");
    /// </code>
    /// </example>
    public void Headers(params string[] headerNames)
    {
        ArgumentNullException.ThrowIfNull(headerNames);
        _options.Rules.Add(new HeaderForwardingRule(headerNames, _clientName, _routeTemplate));
    }
}
